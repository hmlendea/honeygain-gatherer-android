using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Reads the manifests and the layers of the HoneyGain image from the Docker registry.
    /// </summary>
    public sealed class RegistryClient : IRegistryClient
    {
        private const string AccessTokenJsonPropertyName = "token";
        private const int MaximumManifestBytes = 4194304;

        private static readonly JsonSerializerOptions manifestReadOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient httpClient;

        /// <summary>
        /// Initialises a new instance of the <see cref="RegistryClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs the registry requests.</param>
        public RegistryClient(HttpClient httpClient)
        {
            ArgumentNullException.ThrowIfNull(httpClient);

            this.httpClient = httpClient;
        }

        /// <summary>
        /// Obtains an anonymous access token that allows the image to be pulled.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The anonymous access token.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the registry does not return a token.</exception>
        public async Task<string> RequestAccessTokenAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            Uri tokenAddress = RegistryAddressFactory.CreateTokenAddress(settings);

            using HttpResponseMessage response = await httpClient
                .GetAsync(tokenAddress, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            string payload = await response.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            Dictionary<string, JsonElement>? values = TryDeserialize<Dictionary<string, JsonElement>>(payload);

            if (values is null ||
                !values.TryGetValue(AccessTokenJsonPropertyName, out JsonElement tokenElement))
            {
                throw new InvalidOperationException("The registry did not return an access token.");
            }

            if (tokenElement.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("The registry did not return an access token.");
            }

            string? token = tokenElement.GetString();

            if (token is null)
            {
                throw new InvalidOperationException("The registry returned an empty access token.");
            }

            return token;
        }

        /// <summary>
        /// Resolves the platform-specific manifest of the configured image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="accessToken">The token that authorises the request.</param>
        /// <param name="architecture">The required architecture, such as <c>arm64</c>.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The resolved manifest and its digest.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no manifest matches the required architecture.</exception>
        public async Task<ResolvedImageManifest> ResolveManifestAsync(
            GathererSettings settings,
            string accessToken,
            string architecture,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
            ArgumentException.ThrowIfNullOrWhiteSpace(architecture);

            string reference = settings.ImageTag;
            string payload = await GetManifestAsync(settings, accessToken, reference, cancellationToken)
                .ConfigureAwait(false);

            ManifestList? list = TryDeserialize<ManifestList>(payload);

            if (list is null || list.Manifests.Count.Equals(0))
            {
                // The registry may return a platform manifest directly, in which case the tag already
                // identifies the single platform that is available.
                string digest = await ResolveManifestDigestAsync(settings, accessToken, reference, cancellationToken)
                    .ConfigureAwait(false);

                return new ResolvedImageManifest(reference, digest, payload, false);
            }

            ManifestListEntry? entry = list.Manifests
                .Where(candidate => candidate.Platform is not null)
                .FirstOrDefault(candidate => IsRequestedPlatform(candidate.Platform, architecture));

            if (entry is null)
            {
                throw new InvalidOperationException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The image {settings.ImageRepository}:{settings.ImageTag} does not offer a linux/{architecture} platform."));
            }

            if (string.IsNullOrWhiteSpace(entry.Digest))
            {
                throw new InvalidOperationException("The registry returned a platform manifest without a digest.");
            }

            string platformPayload = await GetManifestAsync(settings, accessToken, entry.Digest, cancellationToken)
                .ConfigureAwait(false);

            return new ResolvedImageManifest(entry.Digest, entry.Digest, platformPayload, true);
        }

        /// <summary>
        /// Opens a stream over a layer blob of the image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="accessToken">The token that authorises the request.</param>
        /// <param name="digest">The digest of the layer blob.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The stream over the compressed layer.</returns>
        public async Task<Stream> OpenLayerAsync(
            GathererSettings settings,
            string accessToken,
            string digest,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
            ArgumentException.ThrowIfNullOrWhiteSpace(digest);

            using HttpRequestMessage request = new(
                HttpMethod.Get,
                RegistryAddressFactory.CreateBlobAddress(settings, digest));

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            HttpResponseMessage response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Parses the layers of a platform manifest payload.
        /// </summary>
        /// <param name="manifestPayload">The JSON payload of the manifest.</param>
        /// <returns>The layers of the image.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the payload does not describe any layer.</exception>
        public static IEnumerable<ImageLayer> ParseLayers(string manifestPayload)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(manifestPayload);

            ImageManifest? manifest = TryDeserialize<ImageManifest>(manifestPayload);

            if (manifest is null || manifest.Layers.Count.Equals(0))
            {
                throw new InvalidOperationException("The image manifest does not describe any layer.");
            }

            return manifest.Layers;
        }

        private static T? TryDeserialize<T>(string payload)
            where T : class
        {
            try
            {
                return JsonSerializer.Deserialize<T>(payload, manifestReadOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool IsRequestedPlatform(ManifestPlatform? platform, string architecture)
        {
            if (platform is null)
            {
                return false;
            }

            bool isLinuxOperatingSystem = string.Equals(
                platform.OperatingSystem,
                "linux",
                StringComparison.OrdinalIgnoreCase);
            bool isRequestedArchitecture = string.Equals(
                platform.Architecture,
                architecture,
                StringComparison.OrdinalIgnoreCase);

            return isLinuxOperatingSystem && isRequestedArchitecture;
        }

        private async Task<string> GetManifestAsync(
            GathererSettings settings,
            string accessToken,
            string reference,
            CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = new(
                HttpMethod.Get,
                RegistryAddressFactory.CreateManifestAddress(settings, reference));

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.TryAddWithoutValidation("Accept", RegistryAddressFactory.TagManifestAcceptHeader);

            using HttpResponseMessage response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength > MaximumManifestBytes)
            {
                throw new InvalidOperationException("The image manifest exceeds the supported size.");
            }

            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }

        private async Task<string> ResolveManifestDigestAsync(
            GathererSettings settings,
            string accessToken,
            string reference,
            CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = new(
                HttpMethod.Head,
                RegistryAddressFactory.CreateManifestAddress(settings, reference));

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.TryAddWithoutValidation("Accept", RegistryAddressFactory.TagManifestAcceptHeader);

            using HttpResponseMessage response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            if (response.Headers.TryGetValues("Docker-Content-Digest", out IEnumerable<string>? digests))
            {
                string? digest = digests.FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(digest))
                {
                    return digest;
                }
            }

            if (response.StatusCode.Equals(HttpStatusCode.OK))
            {
                return reference;
            }

            throw new InvalidOperationException("The registry did not report the digest of the image manifest.");
        }
    }
}
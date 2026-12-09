using System;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Produces the registry addresses that the configuration describes.
    /// </summary>
    public static class RegistryAddressFactory
    {
        private const string TagManifestAcceptHeaderValue =
            "application/vnd.oci.image.index.v1+json, " +
            "application/vnd.docker.distribution.manifest.list.v2+json, " +
            "application/vnd.oci.image.manifest.v1+json, " +
            "application/vnd.docker.distribution.manifest.v2+json";

        /// <summary>
        /// Gets the value of the accept header that requests a tag manifest.
        /// </summary>
        public static string TagManifestAcceptHeader => TagManifestAcceptHeaderValue;

        /// <summary>
        /// Builds the address of the access token that the registry requires.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <returns>The absolute token address.</returns>
        public static Uri CreateTokenAddress(GathererSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            return new UriBuilder(Uri.UriSchemeHttps, settings.RegistryAuthenticationHost)
            {
                Path = "/token",
                Query = string.Concat(
                    "service=",
                    Uri.EscapeDataString(settings.RegistryServiceName),
                    "&scope=repository:",
                    settings.ImageRepository,
                    ":pull")
            }.Uri;
        }

        /// <summary>
        /// Builds the address of a manifest of the configured image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="reference">The tag or digest of the manifest.</param>
        /// <returns>The absolute manifest address.</returns>
        public static Uri CreateManifestAddress(GathererSettings settings, string reference)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);

            return new UriBuilder(Uri.UriSchemeHttps, settings.RegistryHost)
            {
                Path = string.Concat(
                    "/v2/",
                    EscapePathSegments(settings.ImageRepository),
                    "/manifests/",
                    EscapePathSegment(reference))
            }.Uri;
        }

        /// <summary>
        /// Builds the address of a blob of the configured image.
        /// </summary>
        /// <param name="settings">The settings that hold the registry addresses.</param>
        /// <param name="digest">The digest of the blob.</param>
        /// <returns>The absolute blob address.</returns>
        public static Uri CreateBlobAddress(GathererSettings settings, string digest)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrWhiteSpace(digest);

            return new UriBuilder(Uri.UriSchemeHttps, settings.RegistryHost)
            {
                Path = string.Concat(
                    "/v2/",
                    EscapePathSegments(settings.ImageRepository),
                    "/blobs/",
                    EscapePathSegment(digest))
            }.Uri;
        }

        private static string EscapePathSegment(string value)
            => Uri.EscapeDataString(value).Replace("%3A", ":", StringComparison.OrdinalIgnoreCase);

        private static string EscapePathSegments(string value)
        {
            string[] segments = value.Split('/', StringSplitOptions.RemoveEmptyEntries);

            for (int index = 0; index < segments.Length; index++)
            {
                segments[index] = Uri.EscapeDataString(segments[index]);
            }

            return string.Join('/', segments);
        }
    }
}
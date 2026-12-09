using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Serves a scripted Docker Registry conversation over the real HTTP stack.
    /// </summary>
    public sealed class RegistryHttpHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, string> manifestPayloads = [];
        private readonly Dictionary<string, byte[]> blobPayloads = [];

        /// <summary>
        /// Gets the requests that were received, in order.
        /// </summary>
        internal List<HttpRequestSnapshot> Requests { get; } = [];

        /// <summary>
        /// Gets or sets the token payload that the token endpoint returns.
        /// </summary>
        internal string? TokenPayload { get; set; }

        /// <summary>
        /// Gets or sets the status that the token endpoint returns.
        /// </summary>
        internal HttpStatusCode TokenStatus { get; set; } = HttpStatusCode.OK;

        /// <summary>
        /// Gets or sets the status that manifest requests return.
        /// </summary>
        internal HttpStatusCode ManifestStatus { get; set; } = HttpStatusCode.OK;

        /// <summary>
        /// Gets or sets the status that blob requests return.
        /// </summary>
        internal HttpStatusCode BlobStatus { get; set; } = HttpStatusCode.OK;

        /// <summary>
        /// Gets or sets the content length that manifest responses declare, when it must be spoofed.
        /// </summary>
        internal long? ManifestContentLengthOverride { get; set; }

        /// <summary>
        /// Gets or sets the digest that the manifest head response reports.
        /// </summary>
        internal string? HeadDigestHeader { get; set; }

        /// <summary>
        /// Registers a manifest payload for a reference.
        /// </summary>
        /// <param name="reference">The tag or digest of the manifest.</param>
        /// <param name="payload">The JSON payload.</param>
        internal void AddManifest(string reference, string payload)
            => manifestPayloads[reference] = payload;

        /// <summary>
        /// Registers a blob payload for a digest.
        /// </summary>
        /// <param name="digest">The digest of the blob.</param>
        /// <param name="payload">The bytes of the blob.</param>
        internal void AddBlob(string digest, byte[] payload)
            => blobPayloads[digest] = payload;

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string pathAndQuery = request.RequestUri is null ? string.Empty : request.RequestUri.PathAndQuery;

            Requests.Add(new HttpRequestSnapshot(
                request.Method.Method,
                pathAndQuery,
                request.Headers.Authorization?.ToString(),
                GetHeader(request, "Accept")));

            if (pathAndQuery.StartsWith("/token", StringComparison.Ordinal))
            {
                return Task.FromResult(CreateResponse(TokenStatus, TokenPayload, "application/json"));
            }

            if (pathAndQuery.Contains("/manifests/", StringComparison.Ordinal))
            {
                return Task.FromResult(CreateManifestResponse(request, pathAndQuery));
            }

            if (pathAndQuery.Contains("/blobs/", StringComparison.Ordinal))
            {
                return Task.FromResult(CreateBlobResponse(pathAndQuery));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static string? GetHeader(HttpRequestMessage request, string name)
        {
            if (request.Headers.TryGetValues(name, out IEnumerable<string>? values))
            {
                return string.Join(", ", values);
            }

            return null;
        }

        private static HttpResponseMessage CreateResponse(HttpStatusCode status, string? payload, string mediaType)
        {
            HttpResponseMessage response = new(status);

            if (payload is not null)
            {
                response.Content = new StringContent(payload, Encoding.UTF8, mediaType);
            }

            return response;
        }

        private HttpResponseMessage CreateManifestResponse(HttpRequestMessage request, string pathAndQuery)
        {
            if (ManifestStatus != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(ManifestStatus);
            }

            if (string.Equals(request.Method.Method, "HEAD", StringComparison.Ordinal))
            {
                HttpResponseMessage headResponse = new(ManifestStatus);

                if (HeadDigestHeader is not null)
                {
                    headResponse.Headers.TryAddWithoutValidation("Docker-Content-Digest", HeadDigestHeader);
                }

                return headResponse;
            }

            foreach (KeyValuePair<string, string> manifest in manifestPayloads)
            {
                if (!pathAndQuery.EndsWith(string.Concat("/manifests/", manifest.Key), StringComparison.Ordinal))
                {
                    continue;
                }

                HttpResponseMessage response = CreateResponse(ManifestStatus, manifest.Value, "application/json");

                if (ManifestContentLengthOverride is not null)
                {
                    response.Content.Headers.ContentLength = ManifestContentLengthOverride;
                }

                return response;
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private HttpResponseMessage CreateBlobResponse(string pathAndQuery)
        {
            if (BlobStatus != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(BlobStatus);
            }

            foreach (KeyValuePair<string, byte[]> blob in blobPayloads)
            {
                if (!pathAndQuery.EndsWith(string.Concat("/blobs/", blob.Key), StringComparison.Ordinal))
                {
                    continue;
                }

                return new HttpResponseMessage(BlobStatus)
                {
                    Content = new ByteArrayContent(blob.Value)
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
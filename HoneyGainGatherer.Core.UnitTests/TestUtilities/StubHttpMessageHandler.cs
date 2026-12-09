using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Serves canned responses for the requests that the registry client makes.
    /// </summary>
    public sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, string> tokenPayloads = [];
        private readonly Dictionary<string, string> manifestPayloads = [];
        private readonly Dictionary<string, byte[]> blobPayloads = [];

        /// <summary>
        /// Gets the addresses that were requested, in order.
        /// </summary>
        public List<string> RequestedAddresses { get; } = [];

        /// <summary>
        /// Registers a token response.
        /// </summary>
        /// <param name="payload">The JSON payload of the response.</param>
        public void AddToken(string payload) => tokenPayloads["/token"] = payload;

        /// <summary>
        /// Registers a manifest response for a reference.
        /// </summary>
        /// <param name="reference">The tag or digest of the manifest.</param>
        /// <param name="payload">The JSON payload of the response.</param>
        public void AddManifest(string reference, string payload)
            => manifestPayloads[reference] = payload;

        /// <summary>
        /// Registers a blob response for a digest.
        /// </summary>
        /// <param name="digest">The digest of the blob.</param>
        /// <param name="payload">The bytes of the blob.</param>
        public void AddBlob(string digest, byte[] payload) => blobPayloads[digest] = payload;

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string path = string.Empty;

            if (request.RequestUri is not null && request.RequestUri.PathAndQuery is string pathAndQuery)
            {
                path = pathAndQuery;
            }

            RequestedAddresses.Add(path);

            if (path.StartsWith("/token", StringComparison.Ordinal))
            {
                return Task.FromResult(CreateJsonResponse(Find(tokenPayloads, "/token")));
            }

            foreach (KeyValuePair<string, string> manifest in manifestPayloads)
            {
                if (path.EndsWith(string.Concat("/manifests/", manifest.Key), StringComparison.Ordinal))
                {
                    return Task.FromResult(CreateJsonResponse(manifest.Value));
                }
            }

            foreach (KeyValuePair<string, byte[]> blob in blobPayloads)
            {
                if (path.EndsWith(string.Concat("/blobs/", blob.Key), StringComparison.Ordinal))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(blob.Value)
                    });
                }
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static string Find(Dictionary<string, string> payloads, string key)
        {
            if (payloads.TryGetValue(key, out string? payload))
            {
                return payload;
            }

            return string.Empty;
        }

        private static HttpResponseMessage CreateJsonResponse(string payload)
            => new(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
    }
}
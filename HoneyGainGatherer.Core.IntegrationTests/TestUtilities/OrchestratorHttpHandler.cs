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
    /// Serves a scripted orchestrator conversation over the real HTTP stack.
    /// </summary>
    internal sealed class OrchestratorHttpHandler : HttpMessageHandler
    {
        /// <summary>
        /// Gets the requests that were received, in order.
        /// </summary>
        public List<OrchestratorHttpRequestSnapshot> Requests { get; } = [];

        /// <summary>
        /// Gets or sets the status that the endpoint returns.
        /// </summary>
        public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

        /// <summary>
        /// Gets or sets the payload that the endpoint returns.
        /// </summary>
        public string ResponsePayload { get; set; } = "{}";

        /// <summary>
        /// Gets or sets the media type of the returned payload.
        /// </summary>
        public string ResponseMediaType { get; set; } = "application/json";

        /// <summary>
        /// Gets or sets an exception that replaces the response entirely.
        /// </summary>
        public Exception? ExceptionToThrow { get; set; }

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            string host = request.RequestUri?.Host ?? string.Empty;
            string pathAndQuery = request.RequestUri?.PathAndQuery ?? string.Empty;

            Requests.Add(new OrchestratorHttpRequestSnapshot(
                request.Method.Method,
                host,
                pathAndQuery,
                request.Headers.Authorization?.ToString(),
                GetHeader(request, "X-Client-ID"),
                GetHeader(request, "X-Request-ID"),
                GetHeader(request, "X-Timestamp")));

            if (ExceptionToThrow is not null)
            {
                return Task.FromException<HttpResponseMessage>(ExceptionToThrow);
            }

            HttpResponseMessage response = new(StatusCode)
            {
                Content = new StringContent(ResponsePayload, Encoding.UTF8, ResponseMediaType)
            };

            return Task.FromResult(response);
        }

        private static string? GetHeader(HttpRequestMessage request, string name)
        {
            if (request.Headers.TryGetValues(name, out IEnumerable<string>? values))
            {
                return string.Join(", ", values);
            }

            return null;
        }
    }
}
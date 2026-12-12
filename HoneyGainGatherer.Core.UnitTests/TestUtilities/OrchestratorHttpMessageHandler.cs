using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Serves canned orchestrator responses and records the requested addresses.
    /// </summary>
    internal sealed class OrchestratorHttpMessageHandler : HttpMessageHandler
    {
        private readonly string payload;

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorHttpMessageHandler"/> class.
        /// </summary>
        /// <param name="payload">The JSON payload that the response carries.</param>
        public OrchestratorHttpMessageHandler(string payload)
        {
            this.payload = payload;
        }

        /// <summary>
        /// Gets the addresses that were requested, in order.
        /// </summary>
        public List<string> RequestedAddresses { get; } = [];

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            cancellationToken.ThrowIfCancellationRequested();

            if (request.RequestUri is not null)
            {
                RequestedAddresses.Add(request.RequestUri.PathAndQuery);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}

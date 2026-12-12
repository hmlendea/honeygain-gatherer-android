using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Fails every retrieval with a scripted exception.
    /// </summary>
    public sealed class FailingOrchestratorClient : IOrchestratorClient
    {
        private readonly Exception failure;

        /// <summary>
        /// Initialises a new instance of the <see cref="FailingOrchestratorClient"/> class.
        /// </summary>
        /// <param name="failure">The exception that every retrieval raises.</param>
        public FailingOrchestratorClient(Exception failure)
        {
            ArgumentNullException.ThrowIfNull(failure);

            this.failure = failure;
        }

        /// <summary>
        /// Gets the number of retrievals that were requested.
        /// </summary>
        public int CallCount { get; private set; }

        /// <inheritdoc/>
        public Task<AccountCredentials> GetAccountAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            CallCount++;

            return Task.FromException<AccountCredentials>(failure);
        }
    }
}
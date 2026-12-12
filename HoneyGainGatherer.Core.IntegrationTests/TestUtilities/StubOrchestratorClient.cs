using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Returns a scripted account and counts the retrieval attempts it received.
    /// </summary>
    public sealed class StubOrchestratorClient : IOrchestratorClient
    {
        private readonly AccountCredentials credentials;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubOrchestratorClient"/> class.
        /// </summary>
        /// <param name="credentials">The account that every retrieval returns.</param>
        public StubOrchestratorClient(AccountCredentials credentials)
        {
            ArgumentNullException.ThrowIfNull(credentials);

            this.credentials = credentials;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="StubOrchestratorClient"/> class with the canonical fixture account.
        /// </summary>
        public StubOrchestratorClient()
            : this(new AccountCredentials("test@example.com", "Parola123!"))
        {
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

            return Task.FromResult(credentials);
        }
    }
}
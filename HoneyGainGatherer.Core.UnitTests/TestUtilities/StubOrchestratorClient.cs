using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides an orchestrator client that returns prepared accounts.
    /// </summary>
    internal sealed class StubOrchestratorClient : IOrchestratorClient
    {
        private readonly Queue<AccountCredentials> accounts;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubOrchestratorClient"/> class.
        /// </summary>
        /// <param name="accounts">The accounts that consecutive requests return, the last of which repeats.</param>
        public StubOrchestratorClient(params AccountCredentials[] accounts)
        {
            this.accounts = new Queue<AccountCredentials>(accounts);
        }

        /// <summary>
        /// Gets or sets an optional exception that the next request throws.
        /// </summary>
        public Exception? FailureToThrow { get; set; }

        /// <summary>
        /// Gets the number of account requests that were served.
        /// </summary>
        public int RequestCount { get; private set; }

        /// <inheritdoc/>
        public Task<AccountCredentials> GetAccountAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            RequestCount += 1;

            if (FailureToThrow is not null)
            {
                Exception failure = FailureToThrow;
                FailureToThrow = null;

                throw failure;
            }

            if (accounts.Count == 0)
            {
                throw new InvalidOperationException("No accounts were prepared.");
            }

            AccountCredentials account = accounts.Dequeue();

            if (accounts.Count == 0)
            {
                accounts.Enqueue(account);
            }

            return Task.FromResult(account);
        }
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Serialises the gatherer runs so that only one image runs at a time.
    /// </summary>
    public sealed class GathererRunCoordinator : IGathererRunCoordinator
    {
        private readonly SemaphoreSlim runSemaphore = new(1, 1);

        /// <summary>
        /// Gets a value indicating whether a run is in progress.
        /// </summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Runs the operation while holding the exclusive run slot.
        /// </summary>
        /// <param name="operation">The operation that performs the run.</param>
        /// <param name="cancellationToken">The token that cancels the run.</param>
        public async Task RunExclusiveAsync(
            Func<CancellationToken, Task> operation,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operation);

            await runSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                IsRunning = true;

                await operation(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                IsRunning = false;
                runSemaphore.Release();
            }
        }
    }
}
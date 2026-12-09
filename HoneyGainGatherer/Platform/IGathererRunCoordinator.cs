using System;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Serialises the gatherer runs so that only one image runs at a time.
    /// </summary>
    public interface IGathererRunCoordinator
    {
        /// <summary>
        /// Gets a value indicating whether a run is in progress.
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Runs the operation while holding the exclusive run slot.
        /// </summary>
        /// <param name="operation">The operation that performs the run.</param>
        /// <param name="cancellationToken">The token that cancels the run.</param>
        Task RunExclusiveAsync(
            Func<CancellationToken, Task> operation,
            CancellationToken cancellationToken);
    }
}
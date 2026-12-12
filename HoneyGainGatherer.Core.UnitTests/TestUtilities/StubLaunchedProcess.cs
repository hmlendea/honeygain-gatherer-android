using System;

using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides a controllable launched process for the tests of the runtime execution.
    /// </summary>
    internal sealed class StubLaunchedProcess : ILaunchedProcess
    {
        /// <summary>
        /// Gets or sets a value indicating whether the process has terminated.
        /// </summary>
        public bool HasTerminated { get; set; }

        /// <summary>
        /// Gets or sets the exit code of the process.
        /// </summary>
        public int ExitCode { get; set; }

        /// <summary>
        /// Gets the number of times that the process was asked to terminate.
        /// </summary>
        public int TerminateCount { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the process was disposed.
        /// </summary>
        public bool WasDisposed { get; private set; }

        /// <summary>
        /// Gets the timeout of the most recent termination wait.
        /// </summary>
        public TimeSpan? LastTimeout { get; private set; }

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <inheritdoc/>
        public bool WaitForTermination(TimeSpan timeout)
        {
            LastTimeout = timeout;

            return HasTerminated;
        }

        /// <inheritdoc/>
        public void Terminate()
        {
            TerminateCount += 1;
            HasTerminated = true;
        }

        /// <inheritdoc/>
        public void Dispose() => WasDisposed = true;

        /// <summary>
        /// Raises one line of output as if the process produced it.
        /// </summary>
        /// <param name="text">The text of the line.</param>
        public void RaiseOutput(string text) => OutputLineProduced?.Invoke(this, new ProcessOutputLine(text));
    }
}

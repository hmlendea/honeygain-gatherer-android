using System;

using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Represents a scripted native process.
    /// </summary>
    public sealed class RecordingLaunchedProcess : ILaunchedProcess
    {
        private readonly bool terminatesImmediately;

        /// <summary>
        /// Initialises a new instance of the <see cref="RecordingLaunchedProcess"/> class.
        /// </summary>
        /// <param name="terminatesImmediately">Whether the process reports an immediate termination.</param>
        /// <param name="exitCode">The exit code that the process reports.</param>
        internal RecordingLaunchedProcess(bool terminatesImmediately, int exitCode)
        {
            this.terminatesImmediately = terminatesImmediately;
            ExitCode = exitCode;
        }

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <inheritdoc/>
        public bool HasTerminated => terminatesImmediately;

        /// <inheritdoc/>
        public int ExitCode { get; }

        /// <summary>
        /// Gets a value indicating whether the process was terminated.
        /// </summary>
        internal bool IsTerminationRequested { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the process was disposed.
        /// </summary>
        internal bool IsDisposed { get; private set; }

        /// <summary>
        /// Gets the timeout that was requested last.
        /// </summary>
        internal TimeSpan? LastTimeout { get; private set; }

        /// <summary>
        /// Raises the output event with the given line.
        /// </summary>
        /// <param name="line">The line that the process wrote.</param>
        internal void EmitOutput(string line)
            => OutputLineProduced?.Invoke(this, new ProcessOutputLine(line));

        /// <inheritdoc/>
        public bool WaitForTermination(TimeSpan timeout)
        {
            LastTimeout = timeout;

            return terminatesImmediately;
        }

        /// <inheritdoc/>
        public void Terminate()
            => IsTerminationRequested = true;

        /// <inheritdoc/>
        public void Dispose()
            => IsDisposed = true;
    }
}
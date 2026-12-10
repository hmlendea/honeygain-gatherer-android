using System;

using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Represents a scripted image execution.
    /// </summary>
    public sealed class StubRuntimeExecution : IRuntimeExecution
    {
        private readonly bool terminatesDuringStartup;
        private bool isDisposed;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubRuntimeExecution"/> class.
        /// </summary>
        /// <param name="terminatesDuringStartup">Whether the execution reports an immediate termination.</param>
        /// <param name="exitCode">The exit code that the execution reports.</param>
        internal StubRuntimeExecution(bool terminatesDuringStartup, int exitCode)
        {
            this.terminatesDuringStartup = terminatesDuringStartup;
            ExitCode = exitCode;
        }

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <inheritdoc/>
        public event EventHandler<int>? Terminated;

        /// <inheritdoc/>
        public bool IsRunning => !terminatesDuringStartup;

        /// <inheritdoc/>
        public int ExitCode { get; }

        /// <summary>
        /// Gets the number of times the execution was stopped.
        /// </summary>
        internal int StopCount { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the execution was disposed.
        /// </summary>
        internal bool IsDisposed => isDisposed;

        /// <inheritdoc/>
        public bool WaitForStartup(TimeSpan window)
            => terminatesDuringStartup;

        /// <inheritdoc/>
        public void Stop()
        {
            StopCount++;
            Terminated?.Invoke(this, ExitCode);
        }

        /// <summary>
        /// Raises the output event with the given line.
        /// </summary>
        /// <param name="line">The line that the image wrote.</param>
        internal void EmitOutput(string line)
            => OutputLineProduced?.Invoke(this, new ProcessOutputLine(line));

        /// <summary>
        /// Raises the termination event, as an image that exits later does.
        /// </summary>
        internal void EmitTermination()
            => Terminated?.Invoke(this, ExitCode);

        /// <inheritdoc/>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;
            StopCount++;
        }
    }
}
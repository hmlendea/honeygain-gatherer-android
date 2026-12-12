using System;

using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides a runtime execution that the tests drive directly.
    /// </summary>
    internal sealed class StubRuntimeExecution : IRuntimeExecution
    {
        /// <summary>
        /// Gets or sets a value indicating whether the execution reports that it terminated during start-up.
        /// </summary>
        public bool WaitForStartupResult { get; set; }

        /// <summary>
        /// Gets or sets the exit code of the execution.
        /// </summary>
        public int ExitCode { get; set; }

        /// <summary>
        /// Gets a value indicating whether the execution was disposed.
        /// </summary>
        public bool WasDisposed { get; private set; }

        /// <summary>
        /// Gets the number of times that the execution was asked to stop.
        /// </summary>
        public int StopCount { get; private set; }

        /// <summary>
        /// Gets or sets a value indicating whether the execution is still running.
        /// </summary>
        public bool IsRunning { get; set; } = true;

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <inheritdoc/>
        public event EventHandler<int>? Terminated;

        /// <inheritdoc/>
        public bool WaitForStartup(TimeSpan window) => WaitForStartupResult;

        /// <inheritdoc/>
        public void Stop()
        {
            StopCount += 1;
            IsRunning = false;
            Terminated?.Invoke(this, ExitCode);
        }

        /// <inheritdoc/>
        public void Dispose() => WasDisposed = true;

        /// <summary>
        /// Raises one line of output as if the image produced it.
        /// </summary>
        /// <param name="text">The text of the line.</param>
        public void RaiseOutput(string text) => OutputLineProduced?.Invoke(this, new ProcessOutputLine(text));

        /// <summary>
        /// Raises the termination event with the current exit code.
        /// </summary>
        public void RaiseTerminated()
        {
            IsRunning = false;
            Terminated?.Invoke(this, ExitCode);
        }
    }
}

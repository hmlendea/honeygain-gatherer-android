using System;

using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Wraps a launched process as a running instance of the image.
    /// </summary>
    /// <param name="process">The process that runs the image.</param>
    public sealed class LaunchedProcessExecution : IRuntimeExecution
    {
        private readonly ILaunchedProcess process;

        private bool isDisposed;

        /// <inheritdoc/>
        public bool IsRunning => !process.HasTerminated;

        /// <inheritdoc/>
        public int ExitCode => process.ExitCode;

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced
        {
            add => process.OutputLineProduced += value;
            remove => process.OutputLineProduced -= value;
        }

        /// <inheritdoc/>
        public event EventHandler<int>? Terminated;

        /// <summary>
        /// Initialises a new instance of the <see cref="LaunchedProcessExecution"/> class.
        /// </summary>
        /// <param name="process">The process that runs the image.</param>
        public LaunchedProcessExecution(ILaunchedProcess process)
        {
            ArgumentNullException.ThrowIfNull(process);

            this.process = process;
        }

        /// <inheritdoc/>
        public bool WaitForStartup(TimeSpan window)
            => process.WaitForTermination(window);

        /// <inheritdoc/>
        public void Stop()
        {
            process.Terminate();
            Terminated?.Invoke(this, ExitCode);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;

            Stop();
            process.Dispose();
        }
    }
}
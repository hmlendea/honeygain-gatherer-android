using System;
using System.Threading;

using DiagnosticsProcess = System.Diagnostics.Process;

namespace HoneyGainGatherer.Core.Processes
{
    /// <summary>
    /// Wraps a diagnostics process and forwards its output and its termination.
    /// </summary>
    public sealed class SystemProcess : ILaunchedProcess
    {
        private readonly DiagnosticsProcess process;
        private bool isDisposed;

        /// <summary>
        /// Initialises a new instance of the <see cref="SystemProcess"/> class.
        /// </summary>
        /// <param name="process">The process to wrap.</param>
        public SystemProcess(DiagnosticsProcess process)
        {
            ArgumentNullException.ThrowIfNull(process);

            this.process = process;

            process.OutputDataReceived += OnOutputDataReceived;
            process.ErrorDataReceived += OnErrorDataReceived;
        }

        /// <inheritdoc/>
        public event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <inheritdoc/>
        public bool HasTerminated
        {
            get
            {
                try
                {
                    return process.HasExited;
                }
                catch (InvalidOperationException)
                {
                    return true;
                }
            }
        }

        /// <inheritdoc/>
        public int ExitCode
        {
            get
            {
                try
                {
                    return process.HasExited ? process.ExitCode : int.MinValue;
                }
                catch (InvalidOperationException)
                {
                    return int.MinValue;
                }
            }
        }

        /// <inheritdoc/>
        public bool WaitForTermination(TimeSpan timeout)
        {
            try
            {
                return process.WaitForExit((int)Math.Clamp(timeout.TotalMilliseconds, 0, int.MaxValue));
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }

        /// <inheritdoc/>
        public void Terminate()
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }
            }
            catch (InvalidOperationException)
            {
                // The process has already terminated, so there is nothing to stop.
            }
            catch (NotSupportedException)
            {
                // The platform does not allow the process tree to be killed, which is acceptable.
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;

            process.OutputDataReceived -= OnOutputDataReceived;
            process.ErrorDataReceived -= OnErrorDataReceived;
            process.Dispose();
        }

        private void OnOutputDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs arguments)
        {
            if (arguments.Data is null)
            {
                return;
            }

            OutputLineProduced?.Invoke(this, new ProcessOutputLine(arguments.Data));
        }

        private void OnErrorDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs arguments)
        {
            if (arguments.Data is null)
            {
                return;
            }

            OutputLineProduced?.Invoke(this, new ProcessOutputLine(arguments.Data));
        }
    }
}
using System;

using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Describes one running instance of the extracted image.
    /// </summary>
    public interface IRuntimeExecution : IDisposable
    {
        /// <summary>
        /// Occurs for every line that the image writes.
        /// </summary>
        event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <summary>
        /// Occurs after the image terminates on its own.
        /// </summary>
        event EventHandler<int>? Terminated;

        /// <summary>
        /// Gets a value indicating whether the image is still running.
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Gets the exit code of the image, valid only after it has terminated.
        /// </summary>
        int ExitCode { get; }

        /// <summary>
        /// Waits for the startup window, during which an immediate failure is expected to surface.
        /// </summary>
        /// <param name="window">The longest time to wait.</param>
        /// <returns><c>true</c> when the image terminated within the window; otherwise, <c>false</c>.</returns>
        bool WaitForStartup(TimeSpan window);

        /// <summary>
        /// Stops the image.
        /// </summary>
        void Stop();
    }
}
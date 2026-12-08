using System;

namespace HoneyGainGatherer.Core.Processes
{
    /// <summary>
    /// Describes a running process.
    /// </summary>
    public interface ILaunchedProcess : IDisposable
    {
        /// <summary>
        /// Occurs for every line that the process writes.
        /// </summary>
        event EventHandler<ProcessOutputLine>? OutputLineProduced;

        /// <summary>
        /// Gets a value indicating whether the process has terminated.
        /// </summary>
        bool HasTerminated { get; }

        /// <summary>
        /// Gets the exit code of the process, which is valid only after it has terminated.
        /// </summary>
        int ExitCode { get; }

        /// <summary>
        /// Waits for the process to terminate.
        /// </summary>
        /// <param name="timeout">The longest time to wait.</param>
        /// <returns><c>true</c> when the process terminated; otherwise, <c>false</c>.</returns>
        bool WaitForTermination(TimeSpan timeout);

        /// <summary>
        /// Requests the termination of the process.
        /// </summary>
        void Terminate();
    }
}
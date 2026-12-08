using System;
using System.Collections.Generic;

namespace HoneyGainGatherer.Core.Processes
{
    /// <summary>
    /// Creates the processes that the gatherer runs.
    /// </summary>
    public interface IProcessLauncher
    {
        /// <summary>
        /// Starts a process.
        /// </summary>
        /// <param name="request">The process to start.</param>
        /// <returns>The running process.</returns>
        ILaunchedProcess Start(ProcessLaunchRequest request);
    }
}
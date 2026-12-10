using System;
using System.Collections.Generic;
using System.IO;

using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records every request that the runtime executor makes and returns a scripted process.
    /// </summary>
    public sealed class RecordingProcessLauncher : IProcessLauncher
    {
        private readonly bool terminatesImmediately;

        /// <summary>
        /// Initialises a new instance of the <see cref="RecordingProcessLauncher"/> class.
        /// </summary>
        /// <param name="terminatesImmediately">Whether the produced process reports an immediate termination.</param>
        /// <param name="exitCode">The exit code that the produced process reports.</param>
        internal RecordingProcessLauncher(bool terminatesImmediately, int exitCode)
        {
            this.terminatesImmediately = terminatesImmediately;
            ExitCode = exitCode;
        }

        /// <summary>
        /// Gets the last request that was received.
        /// </summary>
        internal ProcessLaunchRequest? LastRequest { get; private set; }

        /// <summary>
        /// Gets the last process that was produced.
        /// </summary>
        internal RecordingLaunchedProcess? LastProcess { get; private set; }

        /// <summary>
        /// Gets the exit code that the produced process reports.
        /// </summary>
        internal int ExitCode { get; }

        /// <inheritdoc/>
        public ILaunchedProcess Start(ProcessLaunchRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            LastRequest = request;

            RecordingLaunchedProcess process = new(terminatesImmediately, ExitCode);
            LastProcess = process;

            return process;
        }
    }
}
using System;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Produces scripted runtime executions and records every launch plan it received.
    /// </summary>
    public sealed class StubRuntimeExecutor : IRuntimeExecutor
    {
        private readonly bool terminatesDuringStartup;
        private readonly int exitCode;
        private readonly TaskCompletionSource<bool>? completionSource;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubRuntimeExecutor"/> class.
        /// </summary>
        /// <param name="terminatesDuringStartup">Whether the execution reports an immediate termination.</param>
        /// <param name="exitCode">The exit code that the execution reports.</param>
        /// <param name="completionSource">The signal that is completed when the execution starts.</param>
        internal StubRuntimeExecutor(
            bool terminatesDuringStartup,
            int exitCode,
            TaskCompletionSource<bool>? completionSource)
        {
            this.terminatesDuringStartup = terminatesDuringStartup;
            this.exitCode = exitCode;
            this.completionSource = completionSource;
        }

        /// <summary>
        /// Gets the number of executions that were started.
        /// </summary>
        internal int StartCount { get; private set; }

        /// <summary>
        /// Gets the last plan that was received.
        /// </summary>
        internal RuntimeLaunchPlan? LastPlan { get; private set; }

        /// <summary>
        /// Gets the last execution that was produced.
        /// </summary>
        internal StubRuntimeExecution? LastExecution { get; private set; }

        /// <inheritdoc/>
        public string Description => "a scripted runtime executor";

        /// <inheritdoc/>
        public IRuntimeExecution Start(RuntimeLaunchPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);

            StartCount++;
            LastPlan = plan;

            StubRuntimeExecution execution = new(terminatesDuringStartup, exitCode);
            LastExecution = execution;
            completionSource?.TrySetResult(true);

            return execution;
        }
    }
}
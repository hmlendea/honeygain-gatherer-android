using System.Collections.Generic;

using HoneyGainGatherer.Core.Runtime;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides a runtime executor that returns a prepared execution.
    /// </summary>
    internal sealed class StubRuntimeExecutor : IRuntimeExecutor
    {
        private readonly IRuntimeExecution execution;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubRuntimeExecutor"/> class.
        /// </summary>
        /// <param name="execution">The execution that every start returns.</param>
        public StubRuntimeExecutor(IRuntimeExecution execution)
        {
            this.execution = execution;
        }

        /// <summary>
        /// Gets the plans that were started, in order.
        /// </summary>
        public List<RuntimeLaunchPlan> Plans { get; } = [];

        /// <inheritdoc/>
        public string Description => "stub executor";

        /// <inheritdoc/>
        public IRuntimeExecution Start(RuntimeLaunchPlan plan)
        {
            Plans.Add(plan);

            return execution;
        }
    }
}

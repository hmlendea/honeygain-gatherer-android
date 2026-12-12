using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Records the process requests that the tests submit and returns a prepared process.
    /// </summary>
    internal sealed class RecordingProcessLauncher : IProcessLauncher
    {
        private readonly ILaunchedProcess process;

        /// <summary>
        /// Initialises a new instance of the <see cref="RecordingProcessLauncher"/> class.
        /// </summary>
        /// <param name="process">The process that every start returns.</param>
        public RecordingProcessLauncher(ILaunchedProcess process)
        {
            this.process = process;
        }

        /// <summary>
        /// Gets the most recent request that was submitted.
        /// </summary>
        public ProcessLaunchRequest? LastRequest { get; private set; }

        /// <summary>
        /// Gets the number of processes that were started.
        /// </summary>
        public int StartCount { get; private set; }

        /// <inheritdoc/>
        public ILaunchedProcess Start(ProcessLaunchRequest request)
        {
            LastRequest = request;
            StartCount += 1;

            return process;
        }
    }
}

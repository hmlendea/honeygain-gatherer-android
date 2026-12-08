using System;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Starts the extracted image and returns a handle to it.
    /// </summary>
    public interface IRuntimeExecutor
    {
        /// <summary>
        /// Gets the description of the executor that is shown to the user.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Starts the image and leaves it running.
        /// </summary>
        /// <param name="plan">The plan that describes how the image is started.</param>
        /// <returns>The handle of the running image.</returns>
        IRuntimeExecution Start(RuntimeLaunchPlan plan);
    }
}
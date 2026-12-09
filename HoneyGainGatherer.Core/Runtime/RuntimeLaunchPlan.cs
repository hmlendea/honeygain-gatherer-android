using System.Collections.Generic;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Describes how the extracted image is started.
    /// </summary>
    public sealed class RuntimeLaunchPlan
    {
        /// <summary>
        /// Gets the arguments of the executable, in order.
        /// </summary>
        public List<string> Arguments { get; } = [];

        /// <summary>
        /// Gets the environment variables of the executable.
        /// </summary>
        public Dictionary<string, string> EnvironmentVariables { get; } = [];

        /// <summary>
        /// Gets or sets the runtime root that must be entered when the image cannot run directly.
        /// </summary>
        public string RuntimeRoot { get; set; } = string.Empty;
    }
}
namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Describes the severity of a gatherer log line.
    /// </summary>
    public enum GathererLogLevel
    {
        /// <summary>
        /// Reports the progress of the gatherer.
        /// </summary>
        Info,

        /// <summary>
        /// Reports a recoverable problem.
        /// </summary>
        Warning,

        /// <summary>
        /// Reports a failure.
        /// </summary>
        Error
    }
}
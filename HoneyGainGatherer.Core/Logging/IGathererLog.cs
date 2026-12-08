using System;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Records the progress, the output, and the failures of the gatherer.
    /// </summary>
    public interface IGathererLog
    {
        /// <summary>
        /// Occurs after the progress of the gatherer changes.
        /// </summary>
        event EventHandler<GathererProgress>? ProgressChanged;

        /// <summary>
        /// Records an informational line.
        /// </summary>
        /// <param name="message">The text of the line.</param>
        void WriteInfo(string message);

        /// <summary>
        /// Records a warning line.
        /// </summary>
        /// <param name="message">The text of the line.</param>
        void WriteWarning(string message);

        /// <summary>
        /// Records an error line.
        /// </summary>
        /// <param name="message">The text of the line.</param>
        void WriteError(string message);

        /// <summary>
        /// Records the output of the running image.
        /// </summary>
        /// <param name="message">The text of the line.</param>
        void WriteRuntimeOutput(string message);

        /// <summary>
        /// Reports the current progress of the gatherer.
        /// </summary>
        /// <param name="message">A human-readable description of the current step.</param>
        /// <param name="fraction">The completion fraction, or <c>null</c> when the step is indeterminate.</param>
        void ReportProgress(string message, double? fraction = null);
    }
}
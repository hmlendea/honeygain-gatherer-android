using System;

using NuciLog.Core;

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
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        void WriteInfo(GathererOperation operation, string message, params LogInfo[] details);

        /// <summary>
        /// Records a warning line.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        void WriteWarning(GathererOperation operation, string message, params LogInfo[] details);

        /// <summary>
        /// Records an error line.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="exception">The exception that terminated the step, or <c>null</c>.</param>
        /// <param name="details">The structured details of the line.</param>
        void WriteError(
            GathererOperation operation,
            string message,
            Exception? exception = null,
            params LogInfo[] details);

        /// <summary>
        /// Records the output of the running image.
        /// </summary>
        /// <param name="operation">The operation that produced the output.</param>
        /// <param name="message">The text of the line.</param>
        void WriteRuntimeOutput(GathererOperation operation, string message);

        /// <summary>
        /// Reports the current progress of the gatherer.
        /// </summary>
        /// <param name="operation">The operation that is in progress.</param>
        /// <param name="message">A human-readable description of the current step.</param>
        /// <param name="fraction">The completion fraction, or <c>null</c> when the step is indeterminate.</param>
        /// <param name="details">The structured details of the step.</param>
        void ReportProgress(
            GathererOperation operation,
            string message,
            double? fraction = null,
            params LogInfo[] details);
    }
}
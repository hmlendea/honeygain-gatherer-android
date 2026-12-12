using System;
using System.Collections.Generic;

using HoneyGainGatherer.Core.Logging;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Records gatherer log calls for unit-test assertions.
    /// </summary>
    internal sealed class RecordingGathererLog : IGathererLog
    {
        /// <summary>
        /// Gets the messages recorded by the logger.
        /// </summary>
        public List<string> Messages { get; } = [];

        /// <summary>
        /// Gets the progress reports recorded by the logger.
        /// </summary>
        public List<GathererProgress> ProgressReports { get; } = [];

        /// <inheritdoc/>
        public event EventHandler<GathererProgress>? ProgressChanged;

        /// <inheritdoc/>
        public void WriteInfo(GathererOperation operation, string message, params LogInfo[] details)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void WriteWarning(GathererOperation operation, string message, params LogInfo[] details)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, params LogInfo[] details)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, Exception exception)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void WriteError(
            GathererOperation operation,
            string message,
            Exception exception,
            params LogInfo[] details)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void WriteRuntimeOutput(GathererOperation operation, string message)
            => Messages.Add(message);

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message)
            => Report(message, null);

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message, params LogInfo[] details)
            => Report(message, null);

        /// <inheritdoc/>
        public void ReportProgress(
            GathererOperation operation,
            string message,
            double fraction,
            params LogInfo[] details)
            => Report(message, fraction);

        private void Report(string message, double? fraction)
        {
            Messages.Add(message);
            GathererProgress progress = new(message, fraction);
            ProgressReports.Add(progress);
            ProgressChanged?.Invoke(this, progress);
        }
    }
}

using System;
using System.Collections.Generic;

using HoneyGainGatherer.Core.Logging;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records every line and every progress report without writing to disk.
    /// </summary>
    public sealed class RecordingGathererLog : IGathererLog
    {
        private readonly List<RecordedLogEntry> entries = [];
        private readonly List<GathererProgress> progressReports = [];

        /// <inheritdoc/>
        public event EventHandler<GathererProgress>? ProgressChanged;

        /// <summary>
        /// Gets every recorded line, in order.
        /// </summary>
        public IReadOnlyList<RecordedLogEntry> Entries => entries;

        /// <summary>
        /// Gets every recorded progress report, in order.
        /// </summary>
        public IReadOnlyList<GathererProgress> ProgressReports => progressReports;

        /// <inheritdoc/>
        public void WriteInfo(GathererOperation operation, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, message, details, null));

        /// <inheritdoc/>
        public void WriteWarning(GathererOperation operation, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, message, details, null));

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, message, details, null));

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, Exception exception)
            => entries.Add(new RecordedLogEntry(operation, message, [], exception));

        /// <inheritdoc/>
        public void WriteError(
            GathererOperation operation,
            string message,
            Exception exception,
            params LogInfo[] details)
            => entries.Add(new RecordedLogEntry(operation, message, details, exception));

        /// <inheritdoc/>
        public void WriteRuntimeOutput(GathererOperation operation, string message)
            => entries.Add(new RecordedLogEntry(operation, message, [], null));

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message)
            => ReportProgress(operation, message, [], null);

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message, params LogInfo[] details)
            => ReportProgress(operation, message, details, null);

        /// <inheritdoc/>
        public void ReportProgress(
            GathererOperation operation,
            string message,
            double fraction,
            params LogInfo[] details)
            => ReportProgress(operation, message, details, fraction);

        private void ReportProgress(
            GathererOperation operation,
            string message,
            LogInfo[] details,
            double? fraction)
        {
            entries.Add(new RecordedLogEntry(operation, message, details, null));

            GathererProgress progress = new(message, fraction);
            progressReports.Add(progress);

            ProgressChanged?.Invoke(this, progress);
        }
    }
}
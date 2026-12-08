using System;
using System.IO;
using System.Text;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Appends the log lines of the gatherer to a bounded log file and publishes their progress.
    /// </summary>
    public sealed class GathererLog : IGathererLog
    {
        private const string LogFileName = "gatherer.log";
        private const long MaximumLogFileBytes = 1048576;
        private const string RuntimePrefix = "runtime";

        private readonly object syncRoot = new();
        private readonly string logDirectory;

        /// <summary>
        /// Initialises a new instance of the <see cref="GathererLog"/> class.
        /// </summary>
        /// <param name="logDirectory">The directory that receives the log file.</param>
        public GathererLog(string logDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

            this.logDirectory = logDirectory;
        }

        /// <inheritdoc/>
        public event EventHandler<GathererProgress>? ProgressChanged;

        /// <inheritdoc/>
        public void WriteInfo(string message) => Write(GathererLogLevel.Info, message);

        /// <inheritdoc/>
        public void WriteWarning(string message) => Write(GathererLogLevel.Warning, message);

        /// <inheritdoc/>
        public void WriteError(string message) => Write(GathererLogLevel.Error, message);

        /// <inheritdoc/>
        public void WriteRuntimeOutput(string message) => Write(GathererLogLevel.Info, message, RuntimePrefix);

        /// <inheritdoc/>
        public void ReportProgress(string message, double? fraction = null)
        {
            GathererProgress progress = new(
                message,
                fraction is null ? null : Math.Clamp(fraction.Value, 0, 1));

            Write(GathererLogLevel.Info, message);

            ProgressChanged?.Invoke(this, progress);
        }

        private void Write(GathererLogLevel level, string message, string? prefix = null)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            string sanitisedMessage = message.ReplaceLineEndings(" ").Trim();

            GathererLogEntry entry = new(
                DateTimeOffset.Now,
                level,
                string.IsNullOrWhiteSpace(prefix) ? sanitisedMessage : $"[{prefix}] {sanitisedMessage}");

            lock (syncRoot)
            {
                AppendToFile(entry);
            }
        }

        private void AppendToFile(GathererLogEntry entry)
        {
            try
            {
                Directory.CreateDirectory(logDirectory);

                string path = Path.Combine(logDirectory, LogFileName);

                if (File.Exists(path) && new FileInfo(path).Length > MaximumLogFileBytes)
                {
                    File.Move(path, string.Concat(path, ".old"), true);
                }

                File.AppendAllText(path, string.Concat(entry, Environment.NewLine), Encoding.UTF8);
            }
            catch (IOException)
            {
                // Logging must never interrupt the gatherer, so a failed append is ignored.
            }
            catch (UnauthorizedAccessException)
            {
                // Logging must never interrupt the gatherer, so a failed append is ignored.
            }
        }
    }
}
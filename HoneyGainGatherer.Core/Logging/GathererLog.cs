using System;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Records the lines of the gatherer through a NuciLog logger and publishes their progress.
    /// </summary>
    public sealed class GathererLog : IGathererLog
    {
        private readonly ILogger logger;

        /// <summary>
        /// Initialises a new instance of the <see cref="GathererLog"/> class.
        /// </summary>
        /// <param name="logger">The NuciLog logger that receives the records.</param>
        public GathererLog(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        /// <inheritdoc/>
        public event EventHandler<GathererProgress>? ProgressChanged;

        /// <inheritdoc/>
        public void WriteInfo(GathererOperation operation, string message, params LogInfo[] details)
            => logger.Info(operation, message, details);

        /// <inheritdoc/>
        public void WriteWarning(GathererOperation operation, string message, params LogInfo[] details)
            => logger.Warn(operation, message, details);

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, params LogInfo[] details)
            => logger.Error(operation, message, details);

        /// <inheritdoc/>
        public void WriteError(GathererOperation operation, string message, Exception exception)
            => logger.Error(operation, message, exception);

        /// <inheritdoc/>
        public void WriteError(
            GathererOperation operation,
            string message,
            Exception exception,
            params LogInfo[] details)
            => logger.Error(operation, message, exception, details);

        /// <inheritdoc/>
        public void WriteRuntimeOutput(GathererOperation operation, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            logger.Info(operation, message);
        }

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message)
            => PublishProgress(operation, message, null, []);

        /// <inheritdoc/>
        public void ReportProgress(GathererOperation operation, string message, params LogInfo[] details)
            => PublishProgress(operation, message, null, details);

        /// <inheritdoc/>
        public void ReportProgress(
            GathererOperation operation,
            string message,
            double fraction,
            params LogInfo[] details)
            => PublishProgress(operation, message, fraction, details);

        private void PublishProgress(
            GathererOperation operation,
            string message,
            double? fraction,
            LogInfo[] details)
        {
            double? resolvedFraction = null;

            if (fraction is not null)
            {
                resolvedFraction = Math.Clamp(fraction.Value, 0, 1);
            }

            GathererProgress progress = new(message, resolvedFraction);

            WriteInfo(operation, message, details);

            ProgressChanged?.Invoke(this, progress);
        }
    }
}
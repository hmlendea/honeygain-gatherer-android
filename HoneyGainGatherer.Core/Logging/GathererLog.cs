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
        public void WriteError(
            GathererOperation operation,
            string message,
            Exception? exception = null,
            params LogInfo[] details)
        {
            if (exception is null)
            {
                logger.Error(operation, message, details);

                return;
            }

            logger.Error(operation, message, exception, details);
        }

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
        public void ReportProgress(
            GathererOperation operation,
            string message,
            double? fraction = null,
            params LogInfo[] details)
        {
            GathererProgress progress = new(
                message,
                fraction is null ? null : Math.Clamp(fraction.Value, 0, 1));

            WriteInfo(operation, message, details);

            ProgressChanged?.Invoke(this, progress);
        }
    }
}
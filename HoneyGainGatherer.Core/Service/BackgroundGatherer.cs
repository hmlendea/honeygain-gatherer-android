using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Runtime;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Starts the image once, leaves it running, and restarts it after a configurable delay when it terminates.
    /// </summary>
    public sealed class BackgroundGatherer
    {
        private readonly IImageGatherer gatherer;
        private readonly IGathererLog log;
        private readonly TimeSpan retryInterval;

        /// <summary>
        /// Initialises a new instance of the <see cref="BackgroundGatherer"/> class.
        /// </summary>
        /// <param name="gatherer">The gatherer that starts one image run.</param>
        /// <param name="log">The log that receives every step.</param>
        /// <param name="retryInterval">The interval between retries after a failure.</param>
        public BackgroundGatherer(
            IImageGatherer gatherer,
            IGathererLog log,
            TimeSpan retryInterval)
        {
            ArgumentNullException.ThrowIfNull(gatherer);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(retryInterval.TotalMinutes);

            this.gatherer = gatherer;
            this.log = log;
            this.retryInterval = retryInterval;
        }

        /// <summary>
        /// Runs the image repeatedly until cancellation.
        /// </summary>
        /// <param name="settings">The settings of the gatherer.</param>
        /// <param name="cancellationToken">The token that cancels the loop.</param>
        public async Task RunContinuouslyAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            while (!cancellationToken.IsCancellationRequested)
            {
                GathererRunReport report = await gatherer
                    .RunAsync(settings, cancellationToken)
                    .ConfigureAwait(false);

                // A running image reports a complete, determinate step so that the interface stops
                // indicating an indeterminate start-up; a failed one stays indeterminate until the retry.
                log.ReportProgress(
                    GathererOperation.Gatherer,
                    report.Message,
                    report.Execution is null ? null : 1d,
                    new LogInfo(GathererLogInfoKey.Digest, report.ImageDigest));

                if (report.Execution is null)
                {
                    log.ReportProgress(
                        GathererOperation.Gatherer,
                        string.Create(
                            System.Globalization.CultureInfo.InvariantCulture,
                            $"{report.Message} Retrying in {retryInterval.TotalMinutes} minutes."),
                        null,
                        new LogInfo(GathererLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                    await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);

                    continue;
                }

                bool exited = await WaitForExitOrCancelAsync(
                        report.Execution,
                        cancellationToken)
                    .ConfigureAwait(false);

                report.Execution.Dispose();

                if (!exited)
                {
                    break;
                }

                log.ReportProgress(
                    GathererOperation.Gatherer,
                    string.Create(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $"The image exited with code {report.Execution.ExitCode}. Restarting in {retryInterval.TotalMinutes} minutes."),
                    null,
                    new LogInfo(GathererLogInfoKey.ExitCode, report.Execution.ExitCode),
                    new LogInfo(GathererLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<bool> WaitForExitOrCancelAsync(
            IRuntimeExecution execution,
            CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<bool>();

            void handler(object? sender, int exitCode) => tcs.TrySetResult(true);

            execution.Terminated += handler;

            try
            {
                await Task.WhenAny(
                        tcs.Task,
                        Task.Delay(Timeout.Infinite, cancellationToken))
                    .ConfigureAwait(false);

                return !cancellationToken.IsCancellationRequested && tcs.Task.IsCompleted;
            }
            finally
            {
                execution.Terminated -= handler;
            }
        }

        private static async Task DelayOrCancel(TimeSpan delay, CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                // Cancellation ends the background loop.
            }
        }
    }
}
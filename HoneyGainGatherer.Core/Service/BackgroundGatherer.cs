using System;
using System.Globalization;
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
    public sealed class BackgroundGatherer : IBackgroundGatherer
    {
        private readonly IImageGatherer gatherer;
        private readonly IOrchestratorClient orchestratorClient;
        private readonly IGathererLog log;
        private readonly TimeSpan retryInterval;

        /// <summary>
        /// Initialises a new instance of the <see cref="BackgroundGatherer"/> class.
        /// </summary>
        /// <param name="gatherer">The gatherer that starts one image run.</param>
        /// <param name="orchestratorClient">The client that retrieves a fresh account for every attempt.</param>
        /// <param name="log">The log that receives every step.</param>
        /// <param name="retryInterval">The interval between retries after a failure.</param>
        public BackgroundGatherer(
            IImageGatherer gatherer,
            IOrchestratorClient orchestratorClient,
            IGathererLog log,
            TimeSpan retryInterval)
        {
            ArgumentNullException.ThrowIfNull(gatherer);
            ArgumentNullException.ThrowIfNull(orchestratorClient);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(retryInterval.TotalMinutes);

            this.gatherer = gatherer;
            this.orchestratorClient = orchestratorClient;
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
                GathererRunReport report = null!;
                bool hasReport;

                try
                {
                    // The account is retrieved on every attempt so that a retry always runs with a
                    // freshly assigned account rather than the values of the first attempt.
                    AccountCredentials account = await orchestratorClient
                        .GetAccountAsync(settings, cancellationToken)
                        .ConfigureAwait(false);
                    settings.EmailAddress = account.EmailAddress;
                    settings.Password = account.Password;

                    report = await gatherer
                        .RunAsync(settings, cancellationToken)
                        .ConfigureAwait(false);
                    hasReport = true;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Cancellation ends the background loop.
                    break;
                }
                catch (Exception exception)
                {
                    // A failed attempt never ends the loop or changes the owner's intent; the run is
                    // retried until it succeeds or the owner turns gathering off.
                    hasReport = false;

                    log.WriteError(
                        GathererOperation.Gatherer,
                        "The attempt failed, so the next attempt is scheduled.",
                        exception);

                    log.ReportProgress(
                        GathererOperation.Gatherer,
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"The attempt failed. Retrying in {retryInterval.TotalMinutes} minutes."),
                        new LogInfo(GathererLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));
                }

                if (!hasReport)
                {
                    await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);

                    continue;
                }

                // A running image reports a complete, determinate step so that the interface stops
                // indicating an indeterminate start-up; a failed one stays indeterminate until the retry.
                if (report.Execution is null)
                {
                    log.ReportProgress(
                        GathererOperation.Gatherer,
                        report.Message,
                        new LogInfo(GathererLogInfoKey.Digest, report.ImageDigest));

                    log.ReportProgress(
                        GathererOperation.Gatherer,
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"{report.Message} Retrying in {retryInterval.TotalMinutes} minutes."),
                        new LogInfo(GathererLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                    await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);

                    continue;
                }

                log.ReportProgress(
                    GathererOperation.Gatherer,
                    report.Message,
                    1d,
                    new LogInfo(GathererLogInfoKey.Digest, report.ImageDigest));

                IRuntimeExecution execution = report.Execution;

                bool exited = await WaitForExitOrCancelAsync(
                        execution,
                        cancellationToken)
                    .ConfigureAwait(false);

                execution.Dispose();

                if (!exited)
                {
                    break;
                }

                log.ReportProgress(
                    GathererOperation.Gatherer,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The image exited with code {execution.ExitCode}. Restarting in {retryInterval.TotalMinutes} minutes."),
                    new LogInfo(GathererLogInfoKey.ExitCode, execution.ExitCode),
                    new LogInfo(GathererLogInfoKey.RetryMinutes, retryInterval.TotalMinutes));

                await DelayOrCancel(retryInterval, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<bool> WaitForExitOrCancelAsync(
            IRuntimeExecution execution,
            CancellationToken cancellationToken)
        {
            TaskCompletionSource<bool> completionSource = new();

            void handler(object? sender, int exitCode) => completionSource.TrySetResult(true);

            execution.Terminated += handler;

            try
            {
                await Task.WhenAny(
                        completionSource.Task,
                        Task.Delay(Timeout.Infinite, cancellationToken))
                    .ConfigureAwait(false);

                return !cancellationToken.IsCancellationRequested && completionSource.Task.IsCompleted;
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
                return;
            }
        }
    }
}
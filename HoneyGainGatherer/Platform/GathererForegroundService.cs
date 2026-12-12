using System;
using OperationCanceledException = System.OperationCanceledException;
using System.Threading;
using System.Threading.Tasks;

using Android.App;
using Android.Content;
using Android.OS;
using Java.IO;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Starts the gathered image on boot or after an application update without showing a notification.
    /// </summary>
    [Service(Exported = false, Enabled = true,
        Name = "ro.nucilandia.honeygaingatherer.Platform.GathererForegroundService")]
    public sealed class GathererForegroundService : Service
    {
        private static CancellationTokenSource? cancellationSource;

        /// <summary>
        /// Gets the name of the action that starts the gatherer.
        /// </summary>
        public static string ActionStart => "ro.nucilandia.honeygaingatherer.START";

        /// <summary>
        /// Gets the name of the action that stops the gatherer.
        /// </summary>
        public static string ActionStop => "ro.nucilandia.honeygaingatherer.STOP";

        /// <summary>
        /// Gets a value indicating whether the gatherer is currently running.
        /// </summary>
        public static bool IsGathererRunning => cancellationSource is not null;

        /// <inheritdoc/>
        public override IBinder? OnBind(Intent? intent)
            => null;

        /// <inheritdoc/>
        public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
        {
            if (string.Equals(intent?.Action, ActionStop, StringComparison.Ordinal))
            {
                StopGatherer();

                return StartCommandResult.NotSticky;
            }

            StartGatherer();

            return StartCommandResult.Sticky;
        }

        /// <inheritdoc/>
        public override void OnDestroy()
        {
            StopGatherer();

            base.OnDestroy();
        }

        private void StartGatherer()
        {
            if (cancellationSource is not null)
            {
                return;
            }

            string baseDirectory = GetBaseDirectory();
            ISettingsStore store = GathererPlatform.CreateSettingsStore(baseDirectory);
            GathererSettings settings = store.Load();

            // Gathering runs only while the owner keeps it enabled; a failure never clears the
            // intent, so the retry loop below continues until the owner turns it off.
            if (!settings.IsGatheringEnabled)
            {
                return;
            }

            CancellationTokenSource source = new();

            cancellationSource = source;

            _ = RunAsync(baseDirectory, source);
        }

        private static async Task RunAsync(string baseDirectory, CancellationTokenSource source)
        {
            CancellationToken cancellationToken = source.Token;
            ISettingsStore store = GathererPlatform.CreateSettingsStore(baseDirectory);

            while (!cancellationToken.IsCancellationRequested)
            {
                GathererSettings settings = store.Load();

                if (!settings.IsGatheringEnabled)
                {
                    break;
                }

                AndroidGathererRuntime runtime = new(
                    baseDirectory,
                    settings,
                    GathererPlatform.CreateRuntimePlatform());

                try
                {
                    await runtime.RunContinuouslyAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Cancellation ends the run cleanly.
                    break;
                }
                catch (Exception exception)
                {
                    runtime.ReportFailure(exception);
                }
                finally
                {
                    runtime.Dispose();
                }

                // The runtime ends only on cancellation or on an unrecoverable failure, and both an
                // unexpected end and a failure are retried while the owner keeps gathering enabled.
                if (!await RetryDelayAsync(settings, cancellationToken).ConfigureAwait(false))
                {
                    break;
                }
            }

            Finish(source);
        }

        private static async Task<bool> RetryDelayAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(
                        TimeSpan.FromMinutes(settings.RetryIntervalMinutes),
                        cancellationToken)
                    .ConfigureAwait(false);

                return true;
            }
            catch (TaskCanceledException)
            {
                // Cancellation ends the retry delay and the loop.
                return false;
            }
        }

        private static void Finish(CancellationTokenSource source)
        {
            // Only the loop that owns the current source clears it, so a rapid restart is not
            // cancelled by the loop that is ending.
            if (ReferenceEquals(cancellationSource, source))
            {
                cancellationSource = null;
                GathererProgressState.Clear();
            }

            source.Dispose();
        }

        private string GetBaseDirectory()
        {
            File? filesDirectory = FilesDir;

            if (filesDirectory is null)
            {
                return string.Empty;
            }

            string? absolutePath = filesDirectory.AbsolutePath;

            if (absolutePath is null)
            {
                return string.Empty;
            }

            return absolutePath;
        }

        private void StopGatherer()
        {
            CancellationTokenSource? source = cancellationSource;

            cancellationSource = null;

            source?.Cancel();
            source?.Dispose();

            GathererProgressState.Clear();
        }
    }
}
using System;
using System.Threading;
using System.Threading.Tasks;

using Android.App;
using Android.Content;
using Android.OS;
using Java.IO;

using OperationCanceledException = System.OperationCanceledException;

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

            if (!settings.HasCredentials)
            {
                return;
            }

            AndroidGathererRuntime runtime = new(
                baseDirectory,
                settings,
                GathererPlatform.CreateRuntimePlatform());

            cancellationSource = new CancellationTokenSource();

            _ = RunAsync(runtime, cancellationSource.Token);
        }

        private static async Task RunAsync(AndroidGathererRuntime runtime, CancellationToken cancellationToken)
        {
            try
            {
                await runtime.RunContinuouslyAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Cancellation ends the run cleanly.
                return;
            }
            catch (Exception exception)
            {
                runtime.ReportFailure(exception);
            }
            finally
            {
                runtime.Dispose();
                cancellationSource?.Dispose();
                cancellationSource = null;
                GathererProgressState.Clear();
            }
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
            cancellationSource?.Cancel();
            cancellationSource?.Dispose();
            cancellationSource = null;

            GathererProgressState.Clear();
        }
    }
}
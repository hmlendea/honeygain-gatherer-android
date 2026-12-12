using Android.App;
using Android.Content;
using Android.OS;
using Java.IO;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Platform;

namespace HoneyGainGatherer
{
    /// <summary>
    /// Starts the gatherer after the device boots or the application is updated.
    /// </summary>
    [BroadcastReceiver(
        Exported = true,
        Enabled = true,
        Name = "ro.nucilandia.honeygaingatherer.BootReceiver")]
    [IntentFilter(
        [
            Intent.ActionBootCompleted,
            Intent.ActionMyPackageReplaced,
            "android.intent.action.QUICKBOOT_POWERON"
        ],
        Priority = 1000)]
    public sealed class BootReceiver : BroadcastReceiver
    {
        /// <inheritdoc/>
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null)
            {
                return;
            }

            string baseDirectory = GetBaseDirectory(context);
            ISettingsStore store = GathererPlatform.CreateSettingsStore(baseDirectory);
            GathererSettings settings = store.Load();

            // Automatic start resumes gathering that the owner keeps enabled; it never enables or
            // disables gathering on its own.
            if (!settings.IsAutoStartEnabled ||
                !settings.IsGatheringEnabled ||
                !settings.HasCredentials)
            {
                return;
            }

            Intent serviceIntent = new(context, typeof(GathererForegroundService));
            serviceIntent.SetAction(GathererForegroundService.ActionStart);

            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                context.StartForegroundService(serviceIntent);
            }
            else
            {
                context.StartService(serviceIntent);
            }
        }

        private static string GetBaseDirectory(Context context)
        {
            File? filesDirectory = context.FilesDir;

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
    }
}
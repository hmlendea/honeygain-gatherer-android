using System;

using Android.App;
using Android.Content;
using Android.OS;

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
    public class BootReceiver : BroadcastReceiver
    {
        /// <inheritdoc/>
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null)
            {
                return;
            }

            string baseDirectory = context.FilesDir?.AbsolutePath ?? string.Empty;
            ISettingsStore store = GathererPlatform.CreateSettingsStore(baseDirectory);
            GathererSettings settings = store.Load();

            if (!settings.IsAutoStartEnabled || !settings.HasCredentials)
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
    }
}
using System;

using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;

using AndroidX.Core.Content;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Platform;

namespace HoneyGainGatherer
{
    /// <summary>
    /// Provides the main screen of the gatherer: the state of the image, the manual run, and the settings.
    /// </summary>
    [Activity(
        Label = "@string/app_name",
        MainLauncher = true,
        Exported = true,
        Name = "ro.nucilandia.honeygaingatherer.MainActivity")]
    public class MainActivity : Activity
    {
        private const int PermissionRequestCode = 100;

        private ISettingsStore? settingsStore;
        private BatteryOptimisationHelper? batteryHelper;
        private TextView? statusLabel;
        private TextView? batteryLabel;
        private TextView? logLabel;
        private ProgressBar? progressBar;
        private TextView? progressLabel;
        private TextView? localImagesLabel;
        private Switch? gatherToggle;
        private Android.OS.Handler? progressHandler;
        private Java.Lang.Runnable? progressPoller;

        /// <inheritdoc/>
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            SetContentView(Resource.Layout.activity_main);

            string baseDirectory = FilesDir?.AbsolutePath ?? string.Empty;

            settingsStore = GathererPlatform.CreateSettingsStore(baseDirectory);
            batteryHelper = new BatteryOptimisationHelper(this);

            statusLabel = FindViewById<TextView>(Resource.Id.statusLabel);
            batteryLabel = FindViewById<TextView>(Resource.Id.batteryLabel);
            logLabel = FindViewById<TextView>(Resource.Id.logLabel);
            progressBar = FindViewById<ProgressBar>(Resource.Id.progressBar);
            progressLabel = FindViewById<TextView>(Resource.Id.progressLabel);
            localImagesLabel = FindViewById<TextView>(Resource.Id.localImagesLabel);
            gatherToggle = FindViewById<Switch>(Resource.Id.gatherToggle);

            SystemBarPadding.EnableEdgeToEdge(this);
            SystemBarPadding.ApplyTo(FindViewById<Android.Views.View>(Resource.Id.mainScroll)!);

            BindButtons();

            RequestMissingPermissions();
            RefreshState();
        }

        /// <inheritdoc/>
        protected override void OnResume()
        {
            base.OnResume();

            RefreshToggle();
            RefreshState();
            StartProgressPolling();
        }

        /// <inheritdoc/>
        protected override void OnPause()
        {
            StopProgressPolling();

            base.OnPause();
        }

        private void StartProgressPolling()
        {
            if (progressPoller is not null)
            {
                return;
            }

            progressHandler ??= new Android.OS.Handler(Android.OS.Looper.MainLooper!);

            Java.Lang.Runnable poller = null!;
            poller = new Java.Lang.Runnable(() =>
            {
                RefreshProgress();
                progressHandler?.PostDelayed(poller, 500);
            });

            progressPoller = poller;
            progressHandler.Post(poller);
        }

        private void StopProgressPolling()
        {
            if (progressPoller is null)
            {
                return;
            }

            progressHandler?.RemoveCallbacks(progressPoller);
            progressPoller = null;
        }

        private void RefreshProgress()
        {
            Core.Logging.GathererProgress progress = GathererProgressState.Current;

            if (progressLabel is not null)
            {
                progressLabel.Text = progress.Message;
            }

            if (progressBar is null)
            {
                return;
            }

            if (progress.Fraction is null)
            {
                progressBar.Indeterminate = progress.Message.Length > 0;
                progressBar.Visibility = progress.Message.Length > 0
                    ? Android.Views.ViewStates.Visible
                    : Android.Views.ViewStates.Gone;

                return;
            }

            progressBar.Indeterminate = false;
            progressBar.Progress = (int)Math.Round(progress.Fraction.Value * 100);
            progressBar.Visibility = Android.Views.ViewStates.Visible;
        }

        /// <inheritdoc/>
        public override void OnRequestPermissionsResult(
            int requestCode,
            string[] permissions,
            Android.Content.PM.Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

            if (requestCode.Equals(PermissionRequestCode))
            {
                RefreshState();
            }
        }

        private void BindButtons()
        {
            Button? settingsButton = FindViewById<Button>(Resource.Id.settingsButton);
            Button? batteryButton = FindViewById<Button>(Resource.Id.batteryButton);
            Button? donateButton = FindViewById<Button>(Resource.Id.donateButton);
            Button? clearLogButton = FindViewById<Button>(Resource.Id.clearLogButton);

            if (gatherToggle is not null)
            {
                gatherToggle.CheckedChange += OnToggleCheckedChange;
            }

            if (settingsButton is not null)
            {
                settingsButton.Click += (sender, arguments) => OpenSettings();
            }

            if (batteryButton is not null)
            {
                batteryButton.Click += (sender, arguments) => RequestBatteryExemption();
            }

            if (donateButton is not null)
            {
                donateButton.Click += (sender, arguments) => OpenDonationPage();
            }

            if (clearLogButton is not null)
            {
                clearLogButton.Click += (sender, arguments) => ClearLog();
            }
        }

        private void ClearLog()
        {
            GathererLogReader.Clear(FilesDir?.AbsolutePath ?? string.Empty);
            RefreshLogLabel();

            ShowMessage(GetString(Resource.String.log_cleared));
        }

        private void OnToggleCheckedChange(object? sender, CompoundButton.CheckedChangeEventArgs arguments)
        {
            if (arguments.IsChecked)
            {
                StartGatherer();
            }
            else
            {
                StopGatherer();
            }

            RefreshToggle();
            RefreshState();
        }

        private void RefreshToggle()
        {
            if (gatherToggle is null)
            {
                return;
            }

            bool isRunning = GathererForegroundService.IsGathererRunning;

            // The handler is detached while the state is synchronised so that a refresh does not
            // start or stop the gatherer.
            gatherToggle.CheckedChange -= OnToggleCheckedChange;
            gatherToggle.Checked = isRunning;
            gatherToggle.CheckedChange += OnToggleCheckedChange;
        }

        private void StopGatherer()
        {
            Intent intent = new(this, typeof(GathererForegroundService));
            intent.SetAction(GathererForegroundService.ActionStop);

            StartService(intent);
        }

        private void StartGatherer()
        {
            GathererSettings settings = settingsStore?.Load() ?? new GathererSettings();

            if (!settings.HasCredentials)
            {
                ShowMessage(GetString(Resource.String.credentials_missing));
                OpenSettings();

                return;
            }
            Intent intent = new(this, typeof(GathererForegroundService));
            intent.SetAction(GathererForegroundService.ActionStart);

            StartService(intent);

            RefreshState();
        }

        private void OpenSettings()
        {
            Intent intent = new(this, typeof(SettingsActivity));

            StartActivity(intent);
        }

        private void OpenDonationPage()
        {
            Intent intent = new(Intent.ActionView, Android.Net.Uri.Parse(GathererConstants.DonationUrl));

            if (intent.ResolveActivity(PackageManager!) is null)
            {
                ShowMessage(GetString(Resource.String.donate_page_unavailable));

                return;
            }

            StartActivity(intent);
        }

        private void RequestBatteryExemption()
        {
            if (batteryHelper is null)
            {
                return;
            }

            Intent? intent = batteryHelper.CreateExemptionRequestIntent()
                ?? batteryHelper.CreateSettingsIntent();

            if (intent is null)
            {
                ShowMessage(GetString(Resource.String.battery_unavailable));

                return;
            }

            try
            {
                StartActivity(intent);
            }
            catch (Android.Content.ActivityNotFoundException)
            {
                ShowMessage(GetString(Resource.String.battery_unavailable));
            }
        }

        private void RefreshState()
        {
            bool isRunning = GathererForegroundService.IsGathererRunning;

            if (statusLabel is not null)
            {
                statusLabel.Text = GetString(
                    isRunning ? Resource.String.status_running : Resource.String.status_idle);
            }

            RefreshLocalImages();
            RefreshBatteryLabel();
            RefreshLogLabel();
        }

        private void RefreshBatteryLabel()
        {
            if (batteryLabel is null || batteryHelper is null)
            {
                return;
            }

            batteryLabel.Text = GetString(
                batteryHelper.IsBatteryOptimisationExempt
                    ? Resource.String.battery_exempt
                    : Resource.String.battery_restricted);
        }

        private void RefreshLocalImages()
        {
            if (localImagesLabel is null)
            {
                return;
            }

            Core.Storage.GathererPaths paths = new(FilesDir?.AbsolutePath ?? string.Empty);
            Core.Storage.LocalImageInventory inventory = new(paths);

            Core.Storage.LocalImage? image = inventory.GetEffectiveImage();

            if (image is null)
            {
                localImagesLabel.Text = GetString(Resource.String.local_images_empty);

                return;
            }

            System.Text.StringBuilder builder = new();

            builder.Append(image.Label);
            builder.Append(" (");
            builder.Append(FormatSize(image.SizeInBytes));

            if (!image.IsComplete)
            {
                builder.Append(", ");
                builder.Append(GetString(Resource.String.local_images_incomplete));
            }

            builder.Append(')');

            localImagesLabel.Text = builder.ToString();
        }

        private static string FormatSize(long sizeInBytes)
        {
            string[] units = ["B", "KB", "MB", "GB"];
            double size = sizeInBytes;
            int unit = 0;

            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{size:0.#} {units[unit]}");
        }

        private void RefreshLogLabel()
        {
            if (logLabel is null)
            {
                return;
            }

            System.Collections.Generic.IReadOnlyList<GathererLogEntry> entries =
                GathererLogReader.ReadRecentEntries(
                    FilesDir?.AbsolutePath ?? string.Empty,
                    settingsStore?.Load().MaximumLogLines ?? 1);

            if (entries.Count.Equals(0))
            {
                logLabel.Text = GetString(Resource.String.log_empty);

                return;
            }

            System.Text.StringBuilder builder = new();

            foreach (GathererLogEntry entry in entries)
            {
                builder.AppendLine(entry.Message);
            }

            logLabel.Text = builder.ToString().TrimEnd();
        }

        private void RequestMissingPermissions()
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                return;
            }

            string permission = Android.Manifest.Permission.PostNotifications;

            if (ContextCompat.CheckSelfPermission(this, permission) != Android.Content.PM.Permission.Granted)
            {
                RequestPermissions([permission], PermissionRequestCode);
            }
        }

        private void ShowMessage(string message)
            => Toast.MakeText(this, message, ToastLength.Long)?.Show();
    }
}
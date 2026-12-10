using System;
using System.Collections.Generic;
using System.Globalization;
using Math = System.Math;
using System.Text;
using StringBuilder = System.Text.StringBuilder;

using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Net;
using Uri = Android.Net.Uri;
using Android.OS;
using Android.Views;
using Android.Widget;
using Java.IO;
using Java.Lang;

using AndroidX.Core.Content;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Storage;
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
    public sealed class MainActivity : Activity
    {
        private const int PermissionRequestCode = 100;

        private ISettingsStore? settingsStore;
        private IBatteryOptimisationHelper? batteryHelper;
        private TextView? statusLabel;
        private TextView? batteryLabel;
        private TextView? logEmptyLabel;
        private ListView? logList;
        private ProgressBar? progressBar;
        private TextView? progressLabel;
        private TextView? localImagesLabel;
        private Switch? gatherToggle;
        private Handler? progressHandler;
        private Runnable? progressPoller;
        private List<GathererLogEntry> logEntries = [];

        /// <inheritdoc/>
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            SetContentView(Resource.Layout.activity_main);

            string baseDirectory = GetBaseDirectory();

            settingsStore = GathererPlatform.CreateSettingsStore(baseDirectory);
            batteryHelper = new BatteryOptimisationHelper(this);

            statusLabel = FindViewById<TextView>(Resource.Id.statusLabel);
            batteryLabel = FindViewById<TextView>(Resource.Id.batteryLabel);
            logEmptyLabel = FindViewById<TextView>(Resource.Id.logEmptyLabel);
            logList = FindViewById<ListView>(Resource.Id.logList);
            progressBar = FindViewById<ProgressBar>(Resource.Id.progressBar);
            progressLabel = FindViewById<TextView>(Resource.Id.progressLabel);
            localImagesLabel = FindViewById<TextView>(Resource.Id.localImagesLabel);
            gatherToggle = FindViewById<Switch>(Resource.Id.gatherToggle);

            SystemBarPadding.EnableEdgeToEdge(this);
            SystemBarPadding.ApplyTo(FindViewById<View>(Resource.Id.mainScroll)!);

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

            if (progressHandler is null)
            {
                progressHandler = new Handler(Looper.MainLooper!);
            }

            Runnable poller = null!;
            poller = new Runnable(() =>
            {
                RefreshToggle();
                RefreshState();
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
            GathererProgress progress = GathererProgressState.Current;

            progressLabel?.Text = progress.Message;

            if (progressBar is null)
            {
                return;
            }

            if (progress.Fraction is null)
            {
                progressBar.Indeterminate = progress.Message.Length > 0;
                ViewStates visibility = ViewStates.Gone;

                if (progress.Message.Length > 0)
                {
                    visibility = ViewStates.Visible;
                }

                progressBar.Visibility = visibility;

                return;
            }

            progressBar.Indeterminate = false;
            progressBar.Progress = (int)Math.Round(progress.Fraction.Value * 100);
            progressBar.Visibility = ViewStates.Visible;
        }

        /// <inheritdoc/>
        public override void OnRequestPermissionsResult(
            int requestCode,
            string[] permissions,
            Permission[] grantResults)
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

            gatherToggle?.CheckedChange += OnToggleCheckedChange;

            settingsButton?.Click += (sender, arguments) => OpenSettings();

            batteryButton?.Click += (sender, arguments) => RequestBatteryExemption();

            donateButton?.Click += (sender, arguments) => OpenDonationPage();

            logList?.ItemClick += OnLogItemClick;

            clearLogButton?.Click += (sender, arguments) => ClearLog();
        }

        private void ClearLog()
        {
            GathererLogReader.Clear(GetBaseDirectory());
            RefreshLog();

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
            GathererSettings settings = new();

            if (settingsStore is not null)
            {
                settings = settingsStore.Load();
            }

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
            Intent intent = new(Intent.ActionView, Uri.Parse(GathererConstants.DonationUrl));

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

            Intent? intent = batteryHelper.CreateExemptionRequestIntent();

            if (intent is null)
            {
                intent = batteryHelper.CreateSettingsIntent();
            }

            if (intent is null)
            {
                ShowMessage(GetString(Resource.String.battery_unavailable));

                return;
            }

            try
            {
                StartActivity(intent);
            }
            catch (ActivityNotFoundException)
            {
                ShowMessage(GetString(Resource.String.battery_unavailable));
            }
        }

        private void RefreshState()
        {
            bool isRunning = GathererForegroundService.IsGathererRunning;

            int statusResource = Resource.String.status_idle;

            if (isRunning)
            {
                statusResource = Resource.String.status_running;
            }

            statusLabel?.Text = GetString(statusResource);

            RefreshLocalImages();
            RefreshBatteryLabel();
            RefreshLog();
        }

        private void RefreshBatteryLabel()
        {
            if (batteryLabel is null || batteryHelper is null)
            {
                return;
            }

            int batteryResource = Resource.String.battery_restricted;

            if (batteryHelper.IsBatteryOptimisationExempt)
            {
                batteryResource = Resource.String.battery_exempt;
            }

            batteryLabel.Text = GetString(batteryResource);
        }

        private void RefreshLocalImages()
        {
            if (localImagesLabel is null)
            {
                return;
            }

            GathererPaths paths = new(GetBaseDirectory());
            LocalImageInventory inventory = new(paths);

            LocalImage? image = inventory.GetEffectiveImage();

            if (image is null)
            {
                localImagesLabel.Text = GetString(Resource.String.local_images_empty);

                return;
            }

            StringBuilder builder = new();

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

            return string.Create(CultureInfo.InvariantCulture, $"{size:0.#} {units[unit]}");
        }

        private void RefreshLog()
        {
            if (logList is null || logEmptyLabel is null)
            {
                return;
            }

            logEntries.Clear();
            List<string> summaries = new();

            foreach (string rawLog in GathererLogReader.ReadRecentEntries(GetBaseDirectory(), GetMaximumLogLines()))
            {
                GathererLogEntry entry = new(rawLog);

                logEntries.Add(entry);
                summaries.Add(entry.Summary);
            }

            logList.Adapter = new LogEntryAdapter(this, summaries);

            ViewStates listVisibility = ViewStates.Visible;
            ViewStates emptyVisibility = ViewStates.Gone;

            if (logEntries.Count.Equals(0))
            {
                listVisibility = ViewStates.Gone;
                emptyVisibility = ViewStates.Visible;
            }

            logList.Visibility = listVisibility;
            logEmptyLabel.Visibility = emptyVisibility;
        }

        private void OnLogItemClick(object? sender, AdapterView.ItemClickEventArgs arguments)
        {
            if (arguments.Position < 0 ||
                arguments.Position >= logEntries.Count)
            {
                return;
            }

            AlertDialog.Builder builder = new(this);

            builder.SetTitle(Resource.String.log_raw_title);
            builder.SetMessage(logEntries[arguments.Position].RawLog);
            builder.SetPositiveButton(Android.Resource.String.Ok, OnLogDialogConfirmed);
            builder.Show();
        }

        private static void OnLogDialogConfirmed(object? sender, DialogClickEventArgs arguments)
        {
            // The dialog closes itself once the acknowledgement button is tapped.
        }

        private void RequestMissingPermissions()
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                return;
            }

            string permission = Manifest.Permission.PostNotifications;

            if (ContextCompat.CheckSelfPermission(this, permission) != Permission.Granted)
            {
                RequestPermissions([permission], PermissionRequestCode);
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

        private int GetMaximumLogLines()
        {
            if (settingsStore is null)
            {
                return 1;
            }

            return settingsStore.Load().MaximumLogLines;
        }

        private void ShowMessage(string message)
            => Toast.MakeText(this, message, ToastLength.Long)?.Show();
    }
}
using System;
using System.Collections.Generic;
using Math = System.Math;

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
                if (!StartGatherer())
                {
                    // Gathering cannot begin without complete credentials, so the intent is not
                    // recorded and the toggle returns to the state it had before the tap.
                    RefreshToggle();
                    RefreshState();

                    return;
                }
            }
            else
            {
                SetGatheringRequested(false);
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

            bool isRequested = ReadGatheringRequested();

            // The handler is detached while the state is synchronised so that a refresh does not
            // start or stop the gatherer.
            gatherToggle.CheckedChange -= OnToggleCheckedChange;
            gatherToggle.Checked = isRequested;
            gatherToggle.CheckedChange += OnToggleCheckedChange;
        }

        private bool ReadGatheringRequested()
        {
            if (settingsStore is null)
            {
                return false;
            }

            return settingsStore.Load().IsGatheringEnabled;
        }

        private void StopGatherer()
        {
            Intent intent = new(this, typeof(GathererForegroundService));
            intent.SetAction(GathererForegroundService.ActionStop);

            StartService(intent);
        }

        private bool StartGatherer()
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

                return false;
            }

            SetGatheringRequested(true);

            Intent intent = new(this, typeof(GathererForegroundService));
            intent.SetAction(GathererForegroundService.ActionStart);

            StartService(intent);

            RefreshState();

            return true;
        }

        private void SetGatheringRequested(bool isRequested)
        {
            if (settingsStore is null)
            {
                return;
            }

            GathererSettings settings = settingsStore.Load();

            if (settings.IsGatheringEnabled == isRequested)
            {
                return;
            }

            settings.IsGatheringEnabled = isRequested;
            settingsStore.Save(settings);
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
using System;
using System.Globalization;

using Android.App;
using Android.OS;
using Android.Views;
using Android.Widget;
using Java.IO;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Platform;

namespace HoneyGainGatherer
{
    /// <summary>
    /// Provides the editable settings of the gatherer: the device name, the account, and the start behaviour.
    /// </summary>
    [Activity(
        Label = "@string/settings_title",
        Exported = false,
        Name = "ro.nucilandia.honeygaingatherer.SettingsActivity",
        WindowSoftInputMode = SoftInput.AdjustResize)]
    public sealed class SettingsActivity : Activity
    {
        private ISettingsStore? store;

        private EditText? deviceNameInput;
        private EditText? orchestratorUrlInput;
        private EditText? orchestratorApiKeyInput;
        private EditText? retryIntervalInput;
        private CheckBox? autoStartCheckBox;
        private ScrollView? settingsScroll;

        /// <inheritdoc/>
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            SetContentView(Resource.Layout.activity_settings);

            store = GathererPlatform.CreateSettingsStore(GetBaseDirectory());

            ResolveViews();
            BindButtons();
            LoadSettings();

            SystemBarPadding.EnableEdgeToEdge(this);
            SystemBarPadding.ApplyTo(settingsScroll!);

            ScrollToTop();
        }

        private void ScrollToTop()
        {
            if (settingsScroll is null)
            {
                return;
            }

            // The scroll offset is reset after the first layout pass, and the first field takes
            // focus so that the screen always opens at the device name rather than at whichever
            // row the platform focused last.
            settingsScroll.Post(() =>
            {
                settingsScroll.ScrollTo(0, 0);
                deviceNameInput?.RequestFocus();
                settingsScroll.ScrollTo(0, 0);
            });
        }

        private void ResolveViews()
        {
            deviceNameInput = FindViewById<EditText>(Resource.Id.deviceNameInput);
            orchestratorUrlInput = FindViewById<EditText>(Resource.Id.orchestratorUrlInput);
            orchestratorApiKeyInput = FindViewById<EditText>(Resource.Id.orchestratorApiKeyInput);
            retryIntervalInput = FindViewById<EditText>(Resource.Id.retryIntervalInput);
            autoStartCheckBox = FindViewById<CheckBox>(Resource.Id.autoStartCheckBox);
            settingsScroll = FindViewById<ScrollView>(Resource.Id.settingsScroll);
        }

        private void BindButtons()
        {
            Button? saveButton = FindViewById<Button>(Resource.Id.saveButton);

            if (saveButton is not null)
            {
                saveButton.Click += (sender, arguments) => SaveSettings();
            }
        }

        private void LoadSettings()
        {
            if (store is null)
            {
                return;
            }

            GathererSettings settings = store.Load();

            SetText(deviceNameInput, settings.DeviceName);
            SetText(orchestratorUrlInput, settings.OrchestratorUrl);
            SetText(orchestratorApiKeyInput, settings.OrchestratorApiKey);
            SetText(retryIntervalInput, settings.RetryIntervalMinutes.ToString(CultureInfo.CurrentCulture));

            if (autoStartCheckBox is not null)
            {
                autoStartCheckBox.Checked = settings.IsAutoStartEnabled;
            }
        }

        private void SaveSettings()
        {
            if (store is null)
            {
                return;
            }

            GathererSettings settings = store.Load();
            string deviceName = GetTrimmedText(deviceNameInput);
            string orchestratorUrl = GetTrimmedText(orchestratorUrlInput);
            string orchestratorApiKey = GetText(orchestratorApiKeyInput);

            settings.DeviceName = deviceName;
            settings.OrchestratorUrl = orchestratorUrl;
            settings.OrchestratorApiKey = orchestratorApiKey;
            settings.IsAutoStartEnabled = autoStartCheckBox is not null && autoStartCheckBox.Checked;

            string retryIntervalText = GetTrimmedText(retryIntervalInput);

            if (int.TryParse(retryIntervalText, CultureInfo.CurrentCulture, out int retryInterval))
            {
                settings.RetryIntervalMinutes = retryInterval;
            }

            try
            {
                settings.Validate();
            }
            catch
            {
                ShowMessage(GetString(Resource.String.settings_invalid));

                return;
            }

            store.Save(settings);

            ShowMessage(GetString(Resource.String.settings_saved));
            Finish();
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

        private static string GetText(EditText? input)
        {
            if (input is null || input.Text is null)
            {
                return string.Empty;
            }

            return input.Text;
        }

        private static string GetTrimmedText(EditText? input)
            => GetText(input).Trim();

        private static void SetText(EditText? input, string value)
        {
            if (input is null)
            {
                return;
            }

            input.Text = value;
            input.SetSelection(value.Length);
        }

        private void ShowMessage(string message)
            => Toast.MakeText(this, message, ToastLength.Long)?.Show();
    }
}
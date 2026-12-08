using System;

using Android.App;
using Android.OS;
using Android.Widget;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Runtime;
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
        WindowSoftInputMode = Android.Views.SoftInput.AdjustResize)]
    public class SettingsActivity : Activity
    {
        private ISettingsStore? store;

        private EditText? deviceNameInput;
        private EditText? emailInput;
        private EditText? passwordInput;
        private EditText? retryIntervalInput;
        private CheckBox? autoStartCheckBox;
        private ScrollView? settingsScroll;

        /// <inheritdoc/>
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            SetContentView(Resource.Layout.activity_settings);

            store = GathererPlatform.CreateSettingsStore(FilesDir?.AbsolutePath ?? string.Empty);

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
            emailInput = FindViewById<EditText>(Resource.Id.emailInput);
            passwordInput = FindViewById<EditText>(Resource.Id.passwordInput);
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
            SetText(emailInput, settings.EmailAddress);
            SetText(passwordInput, settings.Password);
            SetText(retryIntervalInput, settings.RetryIntervalMinutes.ToString(System.Globalization.CultureInfo.CurrentCulture));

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

            string deviceName = deviceNameInput?.Text?.Trim() ?? string.Empty;

            GathererSettings settings = store.Load();

            settings.DeviceName = deviceName;
            settings.EmailAddress = emailInput?.Text?.Trim() ?? string.Empty;
            settings.Password = passwordInput?.Text ?? string.Empty;
            settings.IsAutoStartEnabled = autoStartCheckBox?.Checked ?? false;
            settings.RetryIntervalMinutes = int.TryParse(
                (retryIntervalInput?.Text ?? string.Empty).Trim(),
                System.Globalization.CultureInfo.CurrentCulture,
                out int retryInterval)
                ? retryInterval
                : settings.RetryIntervalMinutes;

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
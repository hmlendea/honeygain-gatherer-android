using System;

using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;

using AndroidUri = Android.Net.Uri;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Inspects and requests the battery optimisation exemption that a permanently running gatherer requires.
    /// </summary>
    /// <param name="context">The context that is used to reach the system services.</param>
    public sealed class BatteryOptimisationHelper(Context context)
    {
        private readonly Context context = context
            ?? throw new ArgumentNullException(nameof(context));
        private readonly PowerManager? powerManager = context.GetSystemService(Context.PowerService) as PowerManager;

        /// <summary>
        /// Gets a value indicating whether the application is exempt from battery optimisation.
        /// </summary>
        public bool IsBatteryOptimisationExempt
            => powerManager is not null && powerManager.IsIgnoringBatteryOptimizations(GathererConstants.PackageName);

        /// <summary>
        /// Builds the request that asks the user to exempt the application from battery optimisation.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        public Intent? CreateExemptionRequestIntent()
        {
            Intent intent = new(Settings.ActionRequestIgnoreBatteryOptimizations);

            intent.SetData(AndroidUri.Parse(string.Concat("package:", GathererConstants.PackageName)));

            return IsResolvable(intent) ? intent : null;
        }

        /// <summary>
        /// Builds the request that opens the battery optimisation settings of the platform.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        public Intent? CreateSettingsIntent()
        {
            Intent intent = new(Settings.ActionIgnoreBatteryOptimizationSettings);

            return IsResolvable(intent) ? intent : null;
        }

        private bool IsResolvable(Intent intent)
            => Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu
                ? intent.ResolveActivity(context.PackageManager!) is not null
                : intent.ResolveActivity(context.PackageManager!) is not null;
    }
}
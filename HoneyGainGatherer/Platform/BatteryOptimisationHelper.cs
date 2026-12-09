using System;

using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Android.Provider;

using Uri = Android.Net.Uri;

namespace HoneyGainGatherer.Platform{
    /// <summary>
    /// Inspects and requests the battery optimisation exemption that a permanently running gatherer requires.
    /// </summary>
    /// <param name="context">The context that is used to reach the system services.</param>
    public sealed class BatteryOptimisationHelper : IBatteryOptimisationHelper
    {
        private readonly Context context;

        private readonly PowerManager? powerManager;

        /// <summary>
        /// Gets a value indicating whether the application is exempt from battery optimisation.
        /// </summary>
        public bool IsBatteryOptimisationExempt
            => powerManager is not null && powerManager.IsIgnoringBatteryOptimizations(GathererConstants.PackageName);

        /// <summary>
        /// Initialises a new instance of the <see cref="BatteryOptimisationHelper"/> class.
        /// </summary>
        /// <param name="context">The context that is used to reach the system services.</param>
        public BatteryOptimisationHelper(Context context)
        {
            ArgumentNullException.ThrowIfNull(context);

            this.context = context;
            powerManager = context.GetSystemService(Context.PowerService) as PowerManager;
        }

        /// <summary>
        /// Builds the request that asks the user to exempt the application from battery optimisation.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        public Intent? CreateExemptionRequestIntent()
        {
            Intent intent = new(Settings.ActionRequestIgnoreBatteryOptimizations);

            intent.SetData(Uri.Parse(string.Concat("package:", GathererConstants.PackageName)));

            if (IsResolvable(intent))
            {
                return intent;
            }

            return null;
        }

        /// <summary>
        /// Builds the request that opens the battery optimisation settings of the platform.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        public Intent? CreateSettingsIntent()
        {
            Intent intent = new(Settings.ActionIgnoreBatteryOptimizationSettings);

            if (IsResolvable(intent))
            {
                return intent;
            }

            return null;
        }

        private bool IsResolvable(Intent intent)
            => intent.ResolveActivity(context.PackageManager!) is not null;
    }
}
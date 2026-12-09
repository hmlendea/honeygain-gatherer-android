using Android.Content;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Inspects and requests the battery optimisation exemption that a permanently running gatherer requires.
    /// </summary>
    public interface IBatteryOptimisationHelper
    {
        /// <summary>
        /// Gets a value indicating whether the application is exempt from battery optimisation.
        /// </summary>
        bool IsBatteryOptimisationExempt { get; }

        /// <summary>
        /// Builds the request that asks the user to exempt the application from battery optimisation.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        Intent? CreateExemptionRequestIntent();

        /// <summary>
        /// Builds the request that opens the battery optimisation settings of the platform.
        /// </summary>
        /// <returns>The request, or <c>null</c> when the platform does not support it.</returns>
        Intent? CreateSettingsIntent();
    }
}
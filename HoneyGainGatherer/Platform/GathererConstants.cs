namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Holds the application-wide constant values.
    /// </summary>
    public static class GathererConstants
    {
        /// <summary>
        /// Gets the destination of the donation button, which is shared with the reference projects.
        /// </summary>
        public static string DonationUrl => "https://hmlendea.go.ro/funding";

        /// <summary>
        /// Gets the name of the notification channel of the foreground service.
        /// </summary>
        public static string NotificationChannelId => "gatherer";

        /// <summary>
        /// Gets the identifier of the notification of the foreground service.
        /// </summary>
        public static int NotificationId => 1;

        /// <summary>
        /// Gets the tag that the platform diagnostics use.
        /// </summary>
        public static string LogTag => "HoneyGainGatherer";

        /// <summary>
        /// Gets the package name that the system identifies the application by.
        /// </summary>
        public static string PackageName => "ro.nucilandia.honeygaingatherer";
    }
}
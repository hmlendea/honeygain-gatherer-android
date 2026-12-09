namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Names the environment variables that the HoneyGain image reads.
    /// </summary>
    public static class GathererEnvironmentVariables
    {
        /// <summary>
        /// Gets the name of the variable that holds the e-mail address of the account.
        /// </summary>
        public static string Email
            => "EMAIL";

        /// <summary>
        /// Gets the name of the variable that holds the password of the account.
        /// </summary>
        public static string Password
            => "PASSWORD";

        /// <summary>
        /// Gets the name of the variable that holds the device name that the account registers.
        /// </summary>
        public static string DeviceName
            => "DEVICE_NAME";
    }
}
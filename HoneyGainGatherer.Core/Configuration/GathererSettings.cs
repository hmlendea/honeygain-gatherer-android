using System;

namespace HoneyGainGatherer.Core.Configuration
{
    /// <summary>
    /// Holds the configurable values that drive the gatherer.
    /// </summary>
    public sealed class GathererSettings
    {
        private const string DefaultAuthenticationHost = "auth.docker.io";
        private const long DefaultMaximumExtractedBytes = 4294967296;
        private const int DefaultMaximumArchiveEntries = 200000;
        private const int DefaultMaximumLogLines = 400;
        private const int DefaultRetryIntervalMinutes = 10;
        private const string DefaultRegistryHost = "registry-1.docker.io";
        private const string DefaultRegistryServiceName = "registry.docker.io";
        private const string DefaultRepository = "honeygain/honeygain";
        private const string DefaultTag = "latest";

        /// <summary>
        /// Gets or sets the host of the Docker registry.
        /// </summary>
        public string RegistryHost { get; set; } = DefaultRegistryHost;

        /// <summary>
        /// Gets or sets the host of the Docker registry token service.
        /// </summary>
        public string RegistryAuthenticationHost { get; set; } = DefaultAuthenticationHost;

        /// <summary>
        /// Gets or sets the service name that the token service expects.
        /// </summary>
        public string RegistryServiceName { get; set; } = DefaultRegistryServiceName;

        /// <summary>
        /// Gets or sets the repository of the HoneyGain image.
        /// </summary>
        public string ImageRepository { get; set; } = DefaultRepository;

        /// <summary>
        /// Gets or sets the tag of the HoneyGain image.
        /// </summary>
        public string ImageTag { get; set; } = DefaultTag;

        /// <summary>
        /// Gets or sets the device name that the image registers with HoneyGain.
        /// </summary>
        public string DeviceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the HoneyGain account.
        /// </summary>
        public string EmailAddress { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the HoneyGain account.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the gatherer starts with the device.
        /// </summary>
        public bool IsAutoStartEnabled { get; set; }

        /// <summary>
        /// Gets or sets the largest total size that an image may extract to.
        /// </summary>
        public long MaximumExtractedBytes { get; set; } = DefaultMaximumExtractedBytes;

        /// <summary>
        /// Gets or sets the largest number of entries that an image layer may contain.
        /// </summary>
        public int MaximumArchiveEntries { get; set; } = DefaultMaximumArchiveEntries;

        /// <summary>
        /// Gets or sets the number of log lines that the main screen retains.
        /// </summary>
        public int MaximumLogLines { get; set; } = DefaultMaximumLogLines;

        /// <summary>
        /// Gets or sets the interval between retries after a failed run, in minutes.
        /// </summary>
        public int RetryIntervalMinutes { get; set; } = DefaultRetryIntervalMinutes;

        /// <summary>
        /// Gets a value indicating whether the credentials required for a run are present.
        /// </summary>
        public bool HasCredentials
            => !string.IsNullOrWhiteSpace(DeviceName) &&
                !string.IsNullOrWhiteSpace(EmailAddress) &&
                !string.IsNullOrWhiteSpace(Password);

        /// <summary>
        /// Validates the settings
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(DeviceName))
            {
                throw new ArgumentException("The device name must be provided.", nameof(DeviceName));
            }

            if (string.IsNullOrWhiteSpace(EmailAddress) ||
                !EmailAddress.Contains('@', StringComparison.Ordinal))
            {
                throw new ArgumentException("A valid e-mail address must be provided.", nameof(EmailAddress));
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                throw new ArgumentException("The password must be provided.", nameof(Password));
            }

            if (string.IsNullOrWhiteSpace(RegistryHost))
            {
                throw new ArgumentException("The registry host must be provided.", nameof(RegistryHost));
            }

            if (string.IsNullOrWhiteSpace(ImageRepository))
            {
                throw new ArgumentException("The image repository must be provided.", nameof(ImageRepository));
            }

            if (string.IsNullOrWhiteSpace(ImageTag))
            {
                throw new ArgumentException("The image tag must be provided.", nameof(ImageTag));
            }

            if (MaximumExtractedBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(MaximumExtractedBytes),
                    MaximumExtractedBytes,
                    "The maximum extracted size must be positive.");
            }

            if (MaximumArchiveEntries <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(MaximumArchiveEntries),
                    MaximumArchiveEntries,
                    "The maximum entry count must be positive.");
            }

            if (MaximumLogLines <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(MaximumLogLines),
                    MaximumLogLines,
                    "The maximum log line count must be positive.");
            }

            if (RetryIntervalMinutes <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(RetryIntervalMinutes),
                    RetryIntervalMinutes,
                    "The retry interval must be positive.");
            }
        }
    }
}
using System;
using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Configuration
{
    /// <summary>
    /// Holds the configurable values that drive the gatherer.
    /// </summary>
    public sealed class GathererSettings
    {
        private const string DefaultAuthenticationHost = "auth.docker.io";
        private const string DefaultOrchestratorUrl = "";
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
        /// Gets or sets the URL of the HoneyGain gatherers orchestrator.
        /// </summary>
        public string OrchestratorUrl { get; set; } = DefaultOrchestratorUrl;

        /// <summary>
        /// Gets or sets the API key used to retrieve the account.
        /// </summary>
        public string OrchestratorApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address returned by the orchestrator for the current run.
        /// </summary>
        [JsonIgnore]
        public string EmailAddress { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password returned by the orchestrator for the current run.
        /// </summary>
        [JsonIgnore]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the gatherer starts with the device.
        /// </summary>
        public bool IsAutoStartEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the owner enabled gathering.
        /// </summary>
        /// <remarks>
        /// This value records the intent of the owner and is changed only by the interface; a failure
        /// never clears it, so the retry loop continues until the owner turns gathering off.
        /// </remarks>
        public bool IsGatheringEnabled { get; set; }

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
                !string.IsNullOrWhiteSpace(OrchestratorUrl) &&
                !string.IsNullOrWhiteSpace(OrchestratorApiKey);

        /// <summary>
        /// Validates the settings
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(DeviceName))
            {
                throw new ArgumentException("The device name must be provided.", nameof(DeviceName));
            }

            if (string.IsNullOrWhiteSpace(OrchestratorUrl))
            {
                throw new ArgumentException("The orchestrator URL must be provided.", nameof(OrchestratorUrl));
            }

            if (string.IsNullOrWhiteSpace(OrchestratorApiKey))
            {
                throw new ArgumentException("The orchestrator API key must be provided.", nameof(OrchestratorApiKey));
            }

            if (!Uri.TryCreate(OrchestratorUrl, UriKind.Absolute, out Uri? orchestratorUri))
            {
                throw new ArgumentException("The orchestrator URL must be absolute.", nameof(OrchestratorUrl));
            }

            if (!string.Equals(orchestratorUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The orchestrator URL must use HTTPS.", nameof(OrchestratorUrl));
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
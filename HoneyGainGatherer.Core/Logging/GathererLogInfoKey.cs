using NuciLog.Core;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Defines the structured fields that the gatherer records.
    /// </summary>
    public sealed class GathererLogInfoKey : LogInfoKey
    {
        /// <summary>
        /// Gets the key of the device name.
        /// </summary>
        public static GathererLogInfoKey DeviceName => new(nameof(DeviceName));

        /// <summary>
        /// Gets the key of the e-mail address of the retrieved account.
        /// </summary>
        public static GathererLogInfoKey EmailAddress => new(nameof(EmailAddress));

        /// <summary>
        /// Gets the key of the image repository.
        /// </summary>
        public static GathererLogInfoKey Repository => new(nameof(Repository));

        /// <summary>
        /// Gets the key of the image tag.
        /// </summary>
        public static GathererLogInfoKey Tag => new(nameof(Tag));

        /// <summary>
        /// Gets the key of the image platform.
        /// </summary>
        public static GathererLogInfoKey Platform => new(nameof(Platform));

        /// <summary>
        /// Gets the key of the image digest.
        /// </summary>
        public static GathererLogInfoKey Digest => new(nameof(Digest));

        /// <summary>
        /// Gets the key of the referenced layer or image.
        /// </summary>
        public static GathererLogInfoKey Reference => new(nameof(Reference));

        /// <summary>
        /// Gets the key of the layer count.
        /// </summary>
        public static GathererLogInfoKey LayerCount => new(nameof(LayerCount));

        /// <summary>
        /// Gets the key of the current layer number.
        /// </summary>
        public static GathererLogInfoKey LayerNumber => new(nameof(LayerNumber));

        /// <summary>
        /// Gets the key of a byte count.
        /// </summary>
        public static GathererLogInfoKey ByteCount => new(nameof(ByteCount));

        /// <summary>
        /// Gets the key of a process exit code.
        /// </summary>
        public static GathererLogInfoKey ExitCode => new(nameof(ExitCode));

        /// <summary>
        /// Gets the key of the retry interval, in minutes.
        /// </summary>
        public static GathererLogInfoKey RetryMinutes => new(nameof(RetryMinutes));

        /// <summary>
        /// Gets the key of the number of removed image versions.
        /// </summary>
        public static GathererLogInfoKey RemovedCount => new(nameof(RemovedCount));

        private GathererLogInfoKey(string name)
            : base(name) { }
    }
}

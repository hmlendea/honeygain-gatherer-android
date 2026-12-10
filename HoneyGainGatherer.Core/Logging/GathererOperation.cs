using NuciLog.Core;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Defines the operations that the gatherer reports.
    /// </summary>
    public sealed class GathererOperation : Operation
    {
        /// <summary>
        /// Gets the operation of a general gatherer step.
        /// </summary>
        public static GathererOperation Gatherer => new(nameof(Gatherer));

        /// <summary>
        /// Gets the operation of retrieving the account of the device from the orchestrator.
        /// </summary>
        public static GathererOperation AccountRetrieval => new(nameof(AccountRetrieval));

        /// <summary>
        /// Gets the operation of resolving the latest image manifest.
        /// </summary>
        public static GathererOperation ImageResolution => new(nameof(ImageResolution));

        /// <summary>
        /// Gets the operation of downloading and extracting the image layers.
        /// </summary>
        public static GathererOperation ImageDownload => new(nameof(ImageDownload));

        /// <summary>
        /// Gets the operation of starting and running the image.
        /// </summary>
        public static GathererOperation ImageExecution => new(nameof(ImageExecution));

        /// <summary>
        /// Gets the operation of pruning the superseded image versions.
        /// </summary>
        public static GathererOperation ImageRetention => new(nameof(ImageRetention));

        private GathererOperation(string name)
            : base(name) { }
    }
}

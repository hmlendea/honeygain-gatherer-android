namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Resolves the directories in which the gatherer stores images and logs.
    /// </summary>
    public interface IGathererPaths
    {
        /// <summary>
        /// Gets the directory that holds the downloaded images.
        /// </summary>
        string ImagesDirectory { get; }

        /// <summary>
        /// Gets the directory that holds the log files.
        /// </summary>
        string LogsDirectory { get; }

        /// <summary>
        /// Gets the path of the file that records the active image directory.
        /// </summary>
        string CurrentImagePointerPath { get; }

        /// <summary>
        /// Builds the directory that holds the files of one image version.
        /// </summary>
        /// <param name="platform">The platform of the image, such as <c>linux-arm64</c>.</param>
        /// <param name="digest">The digest of the platform manifest.</param>
        /// <returns>The absolute directory of the image version.</returns>
        string GetImageDirectory(string platform, string digest);

        /// <summary>
        /// Ensures that the directories that the gatherer writes to exist.
        /// </summary>
        void EnsureCreated();
    }
}
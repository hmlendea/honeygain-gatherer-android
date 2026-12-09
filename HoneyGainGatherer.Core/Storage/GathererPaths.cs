using System;
using System.Globalization;
using System.IO;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Resolves the directories in which the gatherer stores images and logs.
    /// </summary>
    /// <param name="baseDirectory">The private application directory that holds every artefact of the gatherer.</param>
    public sealed class GathererPaths : IGathererPaths
    {
        private const string CurrentImagePointerFileName = "current-image";

        private readonly string baseDirectory;

        /// <summary>
        /// Gets the directory that holds the downloaded images.
        /// </summary>
        public string ImagesDirectory
            => Path.Combine(baseDirectory, "images");

        /// <summary>
        /// Gets the directory that holds the log files.
        /// </summary>
        public string LogsDirectory
            => Path.Combine(baseDirectory, "logs");

        /// <summary>
        /// Gets the path of the file that records the active image directory.
        /// </summary>
        public string CurrentImagePointerPath
            => Path.Combine(ImagesDirectory, CurrentImagePointerFileName);

        /// <summary>
        /// Initialises a new instance of the <see cref="GathererPaths"/> class.
        /// </summary>
        /// <param name="baseDirectory">The private application directory.</param>
        public GathererPaths(string baseDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);

            this.baseDirectory = baseDirectory;
        }

        /// <summary>
        /// Builds the directory that holds the files of one image version.
        /// </summary>
        /// <param name="platform">The platform of the image, such as <c>linux-arm64</c>.</param>
        /// <param name="digest">The digest of the platform manifest.</param>
        /// <returns>The absolute directory of the image version.</returns>
        public string GetImageDirectory(string platform, string digest)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(platform);
            ArgumentException.ThrowIfNullOrWhiteSpace(digest);

            return Path.Combine(ImagesDirectory, CreateImageDirectoryName(platform, digest));
        }

        /// <summary>
        /// Builds a file-system-safe name for one image version.
        /// </summary>
        /// <param name="platform">The platform of the image, such as <c>linux-arm64</c>.</param>
        /// <param name="digest">The digest of the platform manifest.</param>
        /// <returns>The name of the image version directory.</returns>
        public static string CreateImageDirectoryName(string platform, string digest)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(platform);
            ArgumentException.ThrowIfNullOrWhiteSpace(digest);

            string sanitisedDigest = digest.Replace("sha256:", string.Empty, StringComparison.Ordinal);

            return string.Create(CultureInfo.InvariantCulture, $"{platform}-{sanitisedDigest}");
        }

        /// <summary>
        /// Builds the path of the runtime root that one image version extracts to.
        /// </summary>
        /// <param name="imageDirectory">The directory of the image version.</param>
        /// <returns>The absolute path of the runtime root.</returns>
        public static string GetRuntimeRoot(string imageDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imageDirectory);

            return Path.Combine(imageDirectory, "rootfs");
        }

        /// <summary>
        /// Ensures that the directories that the gatherer writes to exist.
        /// </summary>
        public void EnsureCreated()
        {
            Directory.CreateDirectory(ImagesDirectory);
            Directory.CreateDirectory(LogsDirectory);
        }
    }
}
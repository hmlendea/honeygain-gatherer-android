using System;
using System.Formats.Tar;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Extracts compressed image layers into the runtime root with bounds on the size and the entry count.
    /// </summary>
    public sealed class ImageExtractor : IImageExtractor
    {
        private const long MaximumCompressionRatio = 200;
        private const UnixFileMode ExecutableFileMode =
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
            UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
        private const UnixFileMode RegularFileMode =
            UnixFileMode.UserRead | UnixFileMode.UserWrite |
            UnixFileMode.GroupRead |
            UnixFileMode.OtherRead;

        private readonly long maximumExtractedBytes;
        private readonly int maximumArchiveEntries;

        /// <summary>
        /// Initialises a new instance of the <see cref="ImageExtractor"/> class.
        /// </summary>
        /// <param name="maximumExtractedBytes">The largest total size that the extracted image may occupy.</param>
        /// <param name="maximumArchiveEntries">The largest number of entries that one layer may contain.</param>
        public ImageExtractor(long maximumExtractedBytes, int maximumArchiveEntries)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumExtractedBytes);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumArchiveEntries);

            this.maximumExtractedBytes = maximumExtractedBytes;
            this.maximumArchiveEntries = maximumArchiveEntries;
        }

        /// <inheritdoc/>
        public Task<long> ExtractLayerAsync(
            Stream layerStream,
            long compressedSize,
            bool isGzipCompressed,
            string runtimeRoot,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(layerStream);
            ArgumentException.ThrowIfNullOrWhiteSpace(runtimeRoot);

            return Task.Run(
                () => ExtractLayer(layerStream, compressedSize, isGzipCompressed, runtimeRoot, cancellationToken),
                cancellationToken);
        }

        private long ExtractLayer(
            Stream layerStream,
            long compressedSize,
            bool isGzipCompressed,
            string runtimeRoot,
            CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(runtimeRoot);

            string canonicalRoot = Path.GetFullPath(runtimeRoot);

            using Stream contentStream = OpenContentStream(layerStream, isGzipCompressed);

            long extractedBytes = 0;
            int entryCount = 0;

            using TarReader reader = new(contentStream, false);

            TarEntry? entry = reader.GetNextEntry(false);

            while (entry is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();

                entryCount++;

                if (entryCount > maximumArchiveEntries)
                {
                    throw new InvalidOperationException("The image layer contains more entries than the application allows.");
                }

                extractedBytes += Math.Max(entry.Length, 0);

                if (extractedBytes > maximumExtractedBytes)
                {
                    throw new InvalidOperationException("The image layer expands to more data than the application allows.");
                }

                ExtractEntry(entry, canonicalRoot);

                entry = reader.GetNextEntry(false);
            }

            bool hasCompressedSize = compressedSize > 0;
            bool exceedsCompressionRatio = extractedBytes / Math.Max(compressedSize, 1) > MaximumCompressionRatio;

            if (hasCompressedSize && exceedsCompressionRatio)
            {
                throw new InvalidOperationException("The image layer compresses too heavily to be extracted safely.");
            }

            return extractedBytes;
        }

        private static Stream OpenContentStream(Stream layerStream, bool isGzipCompressed)
        {
            if (isGzipCompressed)
            {
                return new GZipStream(layerStream, CompressionMode.Decompress, false);
            }

            return layerStream;
        }

        private static void ExtractEntry(TarEntry entry, string canonicalRoot)
        {
            string? entryName = entry.Name;

            if (string.IsNullOrWhiteSpace(entryName))
            {
                return;
            }

            string destination = ResolveDestination(canonicalRoot, entryName);

            string containingDirectory = GetContainingDirectory(destination, canonicalRoot);

            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    Directory.CreateDirectory(destination);
                    break;

                case TarEntryType.GlobalExtendedAttributes:
                case TarEntryType.ExtendedAttributes:
                case TarEntryType.CharacterDevice:
                case TarEntryType.BlockDevice:
                case TarEntryType.Fifo:
                    break;

                case TarEntryType.HardLink:
                    CreateHardLink(entry.LinkName, canonicalRoot, destination, containingDirectory);
                    break;

                case TarEntryType.SymbolicLink:
                    CreateSymbolicLink(canonicalRoot, destination, containingDirectory, entry.LinkName);
                    break;

                default:
                    ExtractRegularFile(entry, destination, containingDirectory);
                    break;
            }
        }

        private static string GetContainingDirectory(string destination, string fallbackDirectory)
        {
            string? containingDirectory = Path.GetDirectoryName(destination);

            if (containingDirectory is null)
            {
                return fallbackDirectory;
            }

            return containingDirectory;
        }

        private static string ResolveDestination(string canonicalRoot, string entryName)
        {
            string normalizedPath = entryName.Replace('\\', '/').TrimStart('/');
            string candidate = Path.GetFullPath(Path.Combine(canonicalRoot, normalizedPath));

            if (!IsWithinRoot(canonicalRoot, candidate))
            {
                throw new InvalidOperationException("The image layer contains an entry that escapes the runtime root.");
            }

            return candidate;
        }

        private static bool IsWithinRoot(string canonicalRoot, string candidate)
        {
            string rootPrefix = string.Concat(canonicalRoot, Path.DirectorySeparatorChar);

            if (canonicalRoot.EndsWith(Path.DirectorySeparatorChar))
            {
                rootPrefix = canonicalRoot;
            }

            return string.Equals(candidate, canonicalRoot, StringComparison.Ordinal) ||
                candidate.StartsWith(rootPrefix, StringComparison.Ordinal);
        }

        private static void CreateHardLink(
            string? linkName,
            string canonicalRoot,
            string destination,
            string containingDirectory)
        {
            if (string.IsNullOrWhiteSpace(linkName))
            {
                return;
            }

            string source = ResolveDestination(canonicalRoot, linkName);

            if (!File.Exists(source))
            {
                return;
            }

            Directory.CreateDirectory(containingDirectory);
            File.Copy(source, destination, true);
        }

        private static void CreateSymbolicLink(
            string canonicalRoot,
            string destination,
            string containingDirectory,
            string? linkName)
        {
            Directory.CreateDirectory(containingDirectory);

            if (string.IsNullOrWhiteSpace(linkName) ||
                File.Exists(destination) ||
                Directory.Exists(destination))
            {
                return;
            }

            // Absolute targets are retained because the guest file system is entered as the root, so every
            // absolute path resolves inside it. Relative targets are validated against the root.
            if (!linkName.StartsWith('/'))
            {
                string linkTarget = Path.GetFullPath(Path.Combine(containingDirectory, linkName));

                if (!IsWithinRoot(canonicalRoot, linkTarget))
                {
                    return;
                }
            }

            File.CreateSymbolicLink(destination, linkName);
        }

        private static void ExtractRegularFile(
            TarEntry entry,
            string destination,
            string containingDirectory)
        {
            Directory.CreateDirectory(containingDirectory);

            if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            using (FileStream outputStream = new(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                entry.DataStream?.CopyTo(outputStream);
            }

            UnixFileMode mode = entry.Mode;

            if (mode.Equals(UnixFileMode.None))
            {
                mode = RegularFileMode;
            }

            if (OperatingSystem.IsWindows())
            {
                return;
            }

            try
            {
                File.SetUnixFileMode(destination, mode | UnixFileMode.UserRead);
            }
            catch (IOException)
            {
                File.SetUnixFileMode(destination, DefaultModeFor(mode));
            }
            catch (UnauthorizedAccessException)
            {
                File.SetUnixFileMode(destination, DefaultModeFor(mode));
            }
        }

        private static UnixFileMode DefaultModeFor(UnixFileMode mode)
        {
            if ((mode & ExecutableFileMode).Equals(UnixFileMode.None))
            {
                return RegularFileMode;
            }

            return ExecutableFileMode;
        }

        /// <summary>
        /// Formats the extraction limits for diagnostics.
        /// </summary>
        /// <returns>The formatted limits.</returns>
        public override string ToString()
            => string.Create(
                CultureInfo.InvariantCulture,
                $"ImageExtractor {{ MaximumExtractedBytes = {maximumExtractedBytes}, MaximumArchiveEntries = {maximumArchiveEntries} }}");
    }
}
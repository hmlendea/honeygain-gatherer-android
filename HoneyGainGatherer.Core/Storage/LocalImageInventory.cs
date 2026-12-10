using System;
using System.Collections.Generic;
using System.IO;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Lists and removes the image versions that are stored on the device.
    /// </summary>
    public sealed class LocalImageInventory : ILocalImageInventory
    {
        private const string DigestPrefix = "sha256:";

        private readonly IGathererPaths paths;

        /// <summary>
        /// Initialises a new instance of the <see cref="LocalImageInventory"/> class.
        /// </summary>
        /// <param name="paths">The directories of the gatherer.</param>
        public LocalImageInventory(IGathererPaths paths)
        {
            ArgumentNullException.ThrowIfNull(paths);

            this.paths = paths;
        }

        /// <summary>
        /// Lists the stored image versions, ordered from the newest to the oldest.
        /// </summary>
        /// <returns>The stored image versions.</returns>
        public IEnumerable<LocalImage> GetAll()
        {
            if (!Directory.Exists(paths.ImagesDirectory))
            {
                return [];
            }

            string activeLabel = ReadActiveLabel();
            List<LocalImage> images = [];

            foreach (string directory in Directory.EnumerateDirectories(paths.ImagesDirectory))
            {
                string label = Path.GetFileName(directory);

                if (label.StartsWith(DigestPrefix, StringComparison.Ordinal))
                {
                    // The pointer file is a file, not a directory, so it cannot appear here, but a
                    // stray digest directory has no platform prefix and is therefore skipped.
                    continue;
                }

                string runtimeRoot = GathererPaths.GetRuntimeRoot(directory);

                images.Add(new LocalImage(
                    label,
                    DeriveDigest(label),
                    File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")),
                    string.Equals(label, activeLabel, StringComparison.Ordinal),
                    GetDirectorySize(directory)));
            }

            images.Sort((left, right) => string.CompareOrdinal(right.Label, left.Label));

            return images;
        }

        /// <summary>
        /// Resolves the image that the device would run.
        /// </summary>
        /// <returns>The active image when the pointer resolves, otherwise the newest complete image, otherwise the newest image, otherwise <c>null</c>.</returns>
        public LocalImage? GetEffectiveImage()
        {
            List<LocalImage> images = new(GetAll());

            if (images.Count.Equals(0))
            {
                return null;
            }

            for (int index = images.Count - 1; index >= 0; index--)
            {
                LocalImage image = images[index];

                if (image.IsActive)
                {
                    return image;
                }
            }

            foreach (LocalImage image in images)
            {
                if (image.IsComplete)
                {
                    return image;
                }
            }

            return images[0];
        }

        /// <summary>
        /// Removes every stored image version except the one with the given label.
        /// </summary>
        /// <param name="label">The label of the image version to keep.</param>
        /// <returns>The number of image versions that were removed.</returns>
        public int RetainOnly(string label)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(label);

            int removed = 0;

            foreach (LocalImage image in GetAll())
            {
                if (string.Equals(image.Label, label, StringComparison.Ordinal))
                {
                    continue;
                }

                if (Remove(image.Label))
                {
                    removed++;
                }
            }

            return removed;
        }

        /// <summary>
        /// Removes an image version and everything that it extracted.
        /// </summary>
        /// <param name="label">The label of the image to remove.</param>
        /// <returns><c>true</c> when the image was removed; otherwise, <c>false</c>.</returns>
        public bool Remove(string label)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(label);

            string directory = Path.Combine(paths.ImagesDirectory, label);

            if (!Directory.Exists(directory))
            {
                return false;
            }

            try
            {
                Directory.Delete(directory, true);

                if (string.Equals(ReadActiveLabel(), label, StringComparison.Ordinal))
                {
                    File.Delete(paths.CurrentImagePointerPath);
                }

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// Derives the manifest digest from the label of an image.
        /// </summary>
        /// <param name="label">The label of the image.</param>
        /// <returns>The digest, or the label when it cannot be derived.</returns>
        public static string DeriveDigest(string label)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(label);

            int separator = label.LastIndexOf('-');

            if (separator < 0 || separator == label.Length - 1)
            {
                return label;
            }

            return string.Concat(DigestPrefix, label[(separator + 1)..]);
        }

        private string ReadActiveLabel()
        {
            if (!File.Exists(paths.CurrentImagePointerPath))
            {
                return string.Empty;
            }

            try
            {
                string directory = File.ReadAllText(paths.CurrentImagePointerPath).Trim();

                if (directory.Length.Equals(0))
                {
                    return string.Empty;
                }

                return Path.GetFileName(directory);
            }
            catch (IOException)
            {
                return string.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }

        private static long GetDirectorySize(string directory)
        {
            long size = 0;

            try
            {
                foreach (string path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
                {
                    FileInfo info = new(path);

                    if (info.Exists)
                    {
                        size += info.Length;
                    }
                }
            }
            catch (IOException)
            {
                return size;
            }
            catch (UnauthorizedAccessException)
            {
                return size;
            }

            return size;
        }
    }
}
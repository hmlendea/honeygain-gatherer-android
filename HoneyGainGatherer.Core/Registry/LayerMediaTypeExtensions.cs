using System;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Provides classification methods for image layer media types.
    /// </summary>
    public static class LayerMediaTypeExtensions
    {
        private const string DockerTarMediaType = "application/vnd.docker.image.rootfs.diff.tar";
        private const string GzipDotSuffix = ".gzip";
        private const string GzipSuffix = "+gzip";
        private const string TarMediaType = "application/vnd.oci.image.layer.v1.tar";

        /// <summary>
        /// Determines whether a layer is compressed with gzip.
        /// </summary>
        /// <param name="mediaType">The media type of the layer.</param>
        /// <returns><c>true</c> when the layer is compressed; otherwise, <c>false</c>.</returns>
        public static bool IsGzipCompressed(string? mediaType)
            => !string.IsNullOrWhiteSpace(mediaType) &&
                (mediaType.EndsWith(GzipSuffix, StringComparison.Ordinal) ||
                    mediaType.EndsWith(GzipDotSuffix, StringComparison.Ordinal));

        /// <summary>
        /// Determines whether a layer holds an uncompressed tar archive.
        /// </summary>
        /// <param name="mediaType">The media type of the layer.</param>
        /// <returns><c>true</c> when the layer is an uncompressed tar archive; otherwise, <c>false</c>.</returns>
        public static bool IsUncompressedTar(string? mediaType)
            => string.Equals(mediaType, TarMediaType, StringComparison.Ordinal) ||
                string.Equals(mediaType, DockerTarMediaType, StringComparison.Ordinal);
    }
}

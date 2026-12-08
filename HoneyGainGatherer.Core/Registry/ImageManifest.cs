using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Describes an image manifest list, which holds one manifest per platform.
    /// </summary>
    public sealed class ManifestList
    {
        /// <summary>
        /// Gets or sets the manifests of the available platforms.
        /// </summary>
        [JsonPropertyName("manifests")]
        public List<ManifestListEntry> Manifests { get; set; } = [];
    }

    /// <summary>
    /// Describes one platform entry of a manifest list.
    /// </summary>
    public sealed class ManifestListEntry
    {
        /// <summary>
        /// Gets or sets the media type of the referenced manifest.
        /// </summary>
        [JsonPropertyName("mediaType")]
        public string MediaType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the digest of the referenced manifest.
        /// </summary>
        [JsonPropertyName("digest")]
        public string Digest { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the platform of the referenced manifest.
        /// </summary>
        [JsonPropertyName("platform")]
        public ManifestPlatform? Platform { get; set; }
    }

    /// <summary>
    /// Describes the platform of a manifest.
    /// </summary>
    public sealed class ManifestPlatform
    {
        /// <summary>
        /// Gets or sets the processor architecture.
        /// </summary>
        [JsonPropertyName("architecture")]
        public string Architecture { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the operating system.
        /// </summary>
        [JsonPropertyName("os")]
        public string OperatingSystem { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the architecture variant, such as the version of the ARM instruction set.
        /// </summary>
        [JsonPropertyName("variant")]
        public string? Variant { get; set; }
    }

    /// <summary>
    /// Describes a platform-specific image manifest.
    /// </summary>
    public sealed class ImageManifest
    {
        /// <summary>
        /// Gets or sets the layers of the image, ordered from the base layer onwards.
        /// </summary>
        [JsonPropertyName("layers")]
        public List<ImageLayer> Layers { get; set; } = [];

        /// <summary>
        /// Gets or sets the descriptor of the image configuration.
        /// </summary>
        [JsonPropertyName("config")]
        public ImageLayer? Config { get; set; }
    }

    /// <summary>
    /// Describes one binary layer of an image manifest.
    /// </summary>
    public sealed class ImageLayer
    {
        /// <summary>
        /// Gets or sets the media type of the layer.
        /// </summary>
        [JsonPropertyName("mediaType")]
        public string MediaType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the digest of the layer.
        /// </summary>
        [JsonPropertyName("digest")]
        public string Digest { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the compressed size of the layer.
        /// </summary>
        [JsonPropertyName("size")]
        public long Size { get; set; }
    }

    /// <summary>
    /// Describes whether a layer is a gzip layer or an uncompressed tar layer.
    /// </summary>
    public static class LayerMediaTypeExtensions
    {
        private const string GzipSuffix = "+gzip";
        private const string GzipDotSuffix = ".gzip";
        private const string TarMediaType = "application/vnd.oci.image.layer.v1.tar";
        private const string DockerTarMediaType = "application/vnd.docker.image.rootfs.diff.tar";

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
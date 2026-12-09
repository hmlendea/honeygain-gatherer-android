using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Registry
{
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
}

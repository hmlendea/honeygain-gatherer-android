using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Registry
{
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
}

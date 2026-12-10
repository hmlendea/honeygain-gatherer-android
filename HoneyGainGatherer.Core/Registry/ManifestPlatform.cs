using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Describes a platform of a manifest.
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
        /// Gets or sets the architecture variant.
        /// </summary>
        [JsonPropertyName("variant")]
        public string? Variant { get; set; }
    }
}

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
}

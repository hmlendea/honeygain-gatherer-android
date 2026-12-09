using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HoneyGainGatherer.Core.Registry
{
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

}
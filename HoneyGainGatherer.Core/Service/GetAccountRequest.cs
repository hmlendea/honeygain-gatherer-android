using System.Text.Json.Serialization;

using NuciAPI.Requests;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Requests the account assigned to a device.
    /// </summary>
    internal sealed class GetAccountRequest : NuciApiRequest
    {
        /// <summary>
        /// Gets or sets the device name.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}

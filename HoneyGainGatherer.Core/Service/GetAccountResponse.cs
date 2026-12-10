using System.Text.Json.Serialization;

using NuciAPI.Responses;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Contains the account assigned to a device.
    /// </summary>
    internal sealed class GetAccountResponse : NuciApiSuccessResponse
    {
        /// <summary>
        /// Gets or sets the account e-mail address.
        /// </summary>
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the account password.
        /// </summary>
        [JsonPropertyName("password")]
        public string Password { get; set; } = string.Empty;
    }
}

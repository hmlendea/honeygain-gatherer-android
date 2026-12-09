using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Retrieves the HoneyGain account that the gatherers orchestrator assigns to a device.
    /// </summary>
    public sealed class OrchestratorClient : IOrchestratorClient
    {
        private const string ClientIdentifier = "HoneyGainGathererAndroid";

        private static readonly JsonSerializerOptions readOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient httpClient;

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs the request.</param>
        public OrchestratorClient(HttpClient httpClient)
        {
            ArgumentNullException.ThrowIfNull(httpClient);

            this.httpClient = httpClient;
        }

        /// <inheritdoc/>
        public async Task<AccountCredentials> GetAccountAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            using HttpRequestMessage request = CreateRequest(settings);

            using HttpResponseMessage response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            string payload = await response.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            GetAccountResponse? account = JsonSerializer.Deserialize<GetAccountResponse>(payload, readOptions);

            if (account is null ||
                string.IsNullOrWhiteSpace(account.Email) ||
                string.IsNullOrWhiteSpace(account.Password))
            {
                throw new InvalidOperationException("The orchestrator did not return a valid HoneyGain account.");
            }

            return new AccountCredentials(account.Email, account.Password);
        }

        private static HttpRequestMessage CreateRequest(GathererSettings settings)
        {
            Uri endpoint = new UriBuilder(settings.OrchestratorUrl.TrimEnd('/'))
            {
                Path = string.Concat(
                    "/Devices/",
                    Uri.EscapeDataString(settings.DeviceName))
            }.Uri;

            HttpRequestMessage request = new(HttpMethod.Get, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.OrchestratorApiKey);
            request.Headers.Add("X-Client-ID", ClientIdentifier);
            request.Headers.Add("X-Request-ID", Guid.NewGuid().ToString().ToUpperInvariant());
            request.Headers.Add(
                "X-Timestamp",
                DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));

            return request;
        }

        private sealed class GetAccountResponse
        {
            /// <summary>
            /// Gets or sets the account e-mail address.
            /// </summary>
            public string Email { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the account password.
            /// </summary>
            public string Password { get; set; } = string.Empty;
        }
    }
}

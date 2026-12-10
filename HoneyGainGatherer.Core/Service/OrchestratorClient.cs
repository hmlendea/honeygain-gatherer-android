using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;

using NuciAPI.Client;
using NuciAPI.Responses;
using NuciLog.Core;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Retrieves the HoneyGain account that the gatherers orchestrator assigns to a device.
    /// </summary>
    public sealed class OrchestratorClient : IOrchestratorClient
    {
        private const string ClientIdentifier = "HoneyGainGathererAndroid";

        private readonly HttpClient httpClient;
        private readonly IGathererLog log;

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs the request.</param>
        /// <param name="log">The log that receives the account-retrieval steps.</param>
        public OrchestratorClient(HttpClient httpClient, IGathererLog log)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            ArgumentNullException.ThrowIfNull(log);

            this.httpClient = httpClient;
            this.log = log;
        }

        /// <inheritdoc/>
        public async Task<AccountCredentials> GetAccountAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            log.WriteInfo(
                GathererOperation.AccountRetrieval,
                "Requesting a HoneyGain account from the orchestrator.",
                new LogInfo(GathererLogInfoKey.DeviceName, settings.DeviceName));

            cancellationToken.ThrowIfCancellationRequested();

            INuciApiClient apiClient = new NuciApiClient(settings.OrchestratorUrl, httpClient);
            NuciApiResponse response = await apiClient
                .SendRequestAsync<GetAccountRequest, GetAccountResponse>(
                    HttpMethod.Get,
                    new GetAccountRequest { Name = settings.DeviceName },
                    new NuciApiRequestAuthorisationInfo
                    {
                        BearerToken = settings.OrchestratorApiKey,
                        ClientId = ClientIdentifier
                    },
                    string.Concat("/Devices/", Uri.EscapeDataString(settings.DeviceName)))
                .ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            if (response is not GetAccountResponse account ||
                !account.IsSuccessful ||
                string.IsNullOrWhiteSpace(account.Email) ||
                string.IsNullOrWhiteSpace(account.Password))
            {
                throw new InvalidOperationException("The orchestrator did not return a valid HoneyGain account.");
            }

            log.WriteInfo(
                GathererOperation.AccountRetrieval,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(GathererLogInfoKey.DeviceName, settings.DeviceName),
                new LogInfo(GathererLogInfoKey.EmailAddress, account.Email));

            return new AccountCredentials(account.Email, account.Password);
        }
    }
}

using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Retrieves the HoneyGain account that the gatherers orchestrator assigns to a device.
    /// </summary>
    public interface IOrchestratorClient
    {
        /// <summary>
        /// Retrieves the account assigned to the configured device.
        /// </summary>
        /// <param name="settings">The settings that hold the endpoint, the API key, and the device name.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The retrieved account credentials.</returns>
        Task<AccountCredentials> GetAccountAsync(GathererSettings settings, CancellationToken cancellationToken);
    }
}

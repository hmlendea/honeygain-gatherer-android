using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Downloads the latest image and runs it.
    /// </summary>
    public interface IImageGatherer
    {
        /// <summary>
        /// Downloads the latest image, extracts it when it changed, and runs it.
        /// </summary>
        /// <param name="settings">The settings that describe the image and the credentials.</param>
        /// <param name="cancellationToken">The token that cancels the run.</param>
        /// <returns>The report of the run.</returns>
        Task<GathererRunReport> RunAsync(GathererSettings settings, CancellationToken cancellationToken);
    }
}
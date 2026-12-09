using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Repeats the gatherer run and applies the retry interval.
    /// </summary>
    public interface IBackgroundGatherer
    {
        /// <summary>
        /// Runs the image repeatedly until cancellation.
        /// </summary>
        /// <param name="settings">The settings of the gatherer.</param>
        /// <param name="cancellationToken">The token that cancels the loop.</param>
        Task RunContinuouslyAsync(GathererSettings settings, CancellationToken cancellationToken);
    }
}
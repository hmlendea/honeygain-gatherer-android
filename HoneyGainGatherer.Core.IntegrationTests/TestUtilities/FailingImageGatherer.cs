using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Fails every run with a scripted exception.
    /// </summary>
    internal sealed class FailingImageGatherer : IImageGatherer
    {
        private readonly Exception failure;

        /// <summary>
        /// Initialises a new instance of the <see cref="FailingImageGatherer"/> class.
        /// </summary>
        /// <param name="failure">The exception that every run raises.</param>
        public FailingImageGatherer(Exception failure)
        {
            ArgumentNullException.ThrowIfNull(failure);

            this.failure = failure;
        }

        /// <summary>
        /// Gets the number of runs that were requested.
        /// </summary>
        public int CallCount { get; private set; }

        /// <inheritdoc/>
        public Task<GathererRunReport> RunAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            CallCount++;

            return Task.FromException<GathererRunReport>(failure);
        }
    }
}
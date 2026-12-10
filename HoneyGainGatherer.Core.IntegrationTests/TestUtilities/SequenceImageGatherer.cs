using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Returns a scripted sequence of run reports and counts the calls it received.
    /// </summary>
    public sealed class SequenceImageGatherer : IImageGatherer
    {
        private readonly System.Collections.Generic.Queue<GathererRunReport> reports;

        /// <summary>
        /// Initialises a new instance of the <see cref="SequenceImageGatherer"/> class.
        /// </summary>
        /// <param name="reports">The reports to return, in order; the last repeats once exhausted.</param>
        public SequenceImageGatherer(params GathererRunReport[] reports)
        {
            this.reports = new System.Collections.Generic.Queue<GathererRunReport>(reports);
            LastReport = reports[reports.Length - 1];
        }

        /// <summary>
        /// Gets the number of runs that were requested.
        /// </summary>
        public int CallCount { get; private set; }

        /// <summary>
        /// Gets the last report that was returned.
        /// </summary>
        public GathererRunReport LastReport { get; }

        /// <inheritdoc/>
        public Task<GathererRunReport> RunAsync(GathererSettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            CallCount++;

            GathererRunReport report = reports.Count > 1 ? reports.Dequeue() : LastReport;

            return Task.FromResult(report);
        }
    }
}
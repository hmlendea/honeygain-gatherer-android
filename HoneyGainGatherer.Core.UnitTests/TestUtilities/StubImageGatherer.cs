using System;
using System.Collections.Generic;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides a gatherer that returns prepared reports and records the settings that it received.
    /// </summary>
    internal sealed class StubImageGatherer : IImageGatherer
    {
        private readonly Queue<GathererRunReport> reports;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubImageGatherer"/> class.
        /// </summary>
        /// <param name="reports">The reports that consecutive runs return, the last of which repeats.</param>
        public StubImageGatherer(params GathererRunReport[] reports)
        {
            this.reports = new Queue<GathererRunReport>(reports);
        }

        /// <summary>
        /// Gets or sets an optional exception that the next run throws.
        /// </summary>
        public Exception? FailureToThrow { get; set; }

        /// <summary>
        /// Gets or sets an optional action that runs after every completed run.
        /// </summary>
        public Action? OnRunCompleted { get; set; }

        /// <summary>
        /// Gets the number of runs that were requested.
        /// </summary>
        public int RunCount { get; private set; }

        /// <summary>
        /// Gets the credential snapshots that were captured at the start of every run.
        /// </summary>
        public List<string> ObservedEmailAddresses { get; } = [];

        /// <inheritdoc/>
        public System.Threading.Tasks.Task<GathererRunReport> RunAsync(
            GathererSettings settings,
            System.Threading.CancellationToken cancellationToken)
        {
            RunCount += 1;
            ObservedEmailAddresses.Add(settings.EmailAddress);

            if (FailureToThrow is not null)
            {
                Exception failure = FailureToThrow;
                FailureToThrow = null;

                OnRunCompleted?.Invoke();

                throw failure;
            }

            GathererRunReport report = Dequeue();
            OnRunCompleted?.Invoke();

            return System.Threading.Tasks.Task.FromResult(report);
        }

        private GathererRunReport Dequeue()
        {
            if (reports.Count == 0)
            {
                throw new InvalidOperationException("No reports were prepared.");
            }

            GathererRunReport report = reports.Dequeue();

            if (reports.Count == 0)
            {
                reports.Enqueue(report);
            }

            return report;
        }
    }
}

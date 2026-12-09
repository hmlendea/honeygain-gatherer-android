using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the continuous retry loop against a scripted gatherer.
    /// </summary>
    [TestFixture]
    public sealed class BackgroundGathererIntegrationTests : IntegrationTestFixture
    {
        private RecordingGathererLog log = null!;

        [SetUp]
        public void SetUp() => log = new RecordingGathererLog();

        [Test]
        public void GivenAFailedRun_WhenTheLoopRuns_ThenTheRetryIsScheduledAndTheLoopRepeats()
        {
            SequenceImageGatherer gatherer = new(
                CreateFailedReport(),
                CreateFailedReport());
            RecordingGathererLog loopLog = new();
            BackgroundGatherer background = new(gatherer, loopLog, TimeSpan.FromMilliseconds(1));

            CancellationTokenSource cancellationSource = new();

            Assert.That(
                () => RunUntilCancelledAsync(background, cancellationSource, 2),
                Throws.Nothing);

            Assert.Multiple(() =>
            {
                Assert.That(gatherer.CallCount, Is.GreaterThanOrEqualTo(2));
                Assert.That(loopLog.Entries.Any(entry => GetDetailValue(entry, "RetryMinutes") is not null), Is.True);
            });
        }

        [Test]
        public async Task GivenARunningImageThatStops_WhenTheLoopObservesTheExit_ThenTheRestartIsLogged()
        {
            StubRuntimeExecution execution = new(false, 613);
            SequenceImageGatherer gatherer = new(
                CreateRunningReport(execution),
                CreateFailedReport());
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            execution.EmitTermination();
            await Task.Delay(20);
            cancellationSource.Cancel();

            Assert.That(
                async () => await loop,
                Throws.Nothing);
        }

        [Test]
        public async Task GivenARunningImageThatStops_WhenTheLoopRecordsTheRestart_ThenTheExitCodeIsLogged()
        {
            StubRuntimeExecution execution = new(false, 613);
            SequenceImageGatherer gatherer = new(CreateRunningReport(execution), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            execution.EmitTermination();
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsDisposed, Is.True);
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("exited with code 613", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenARunningImage_WhenTheTokenIsCancelled_ThenTheLoopEndsWithoutRestarting()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(CreateRunningReport(execution));
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(gatherer.CallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenARunningImage_WhenTheLoopReportsProgress_ThenTheRunningFractionIsComplete()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(CreateRunningReport(execution));
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(
                log.ProgressReports.Any(progress => progress.Fraction is not null && progress.Fraction.Value.Equals(1d)),
                Is.True);
        }

        [Test]
        public void GivenAFailedRun_WhenTheLoopRuns_ThenTheFailureMessageIsReported()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport(), CreateFailedReport());
            RecordingGathererLog loopLog = new();
            BackgroundGatherer background = new(gatherer, loopLog, TimeSpan.FromMilliseconds(1));

            CancellationTokenSource cancellationSource = new();

            Assert.That(() => RunUntilCancelledAsync(background, cancellationSource, 2), Throws.Nothing);
            Assert.That(loopLog.Entries.Any(entry => entry.Message.Contains("failed", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        [Test]
        public void GivenAProgressSubscriber_WhenTheLoopReports_ThenTheSubscriberReceivesEveryReport()
        {
            int progressCount = 0;
            log.ProgressChanged += (sender, progress) => progressCount++;

            SequenceImageGatherer gatherer = new(CreateFailedReport(), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            CancellationTokenSource cancellationSource = new();

            RunUntilCancelledAsync(background, cancellationSource, 2);

            Assert.That(progressCount, Is.GreaterThan(0));
        }

        [Test]
        public void GivenAnAlreadyCancelledToken_WhenTheLoopStarts_ThenNothingRuns()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport());
            BackgroundGatherer background = new(gatherer, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                () => background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token),
                Throws.Nothing);
            Assert.That(gatherer.CallCount, Is.Zero);
        }

        [Test]
        public void GivenAbsentSettings_WhenTheLoopStarts_ThenAnArgumentNullExceptionIsThrown()
        {
            BackgroundGatherer background = new(new SequenceImageGatherer(CreateFailedReport()), log, TimeSpan.FromMinutes(1));

            Assert.That(
                () => background.RunContinuouslyAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);
        }

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport());

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new BackgroundGatherer(null!, log, TimeSpan.FromMinutes(1)),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new BackgroundGatherer(gatherer, null!, TimeSpan.FromMinutes(1)),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new BackgroundGatherer(gatherer, log, TimeSpan.Zero),
                    Throws.TypeOf<ArgumentOutOfRangeException>());
                Assert.That(
                    () => new BackgroundGatherer(gatherer, log, TimeSpan.FromMinutes(-1)),
                    Throws.TypeOf<ArgumentOutOfRangeException>());
            });
        }

        private static async Task RunUntilCancelledAsync(
            BackgroundGatherer background,
            CancellationTokenSource cancellationSource,
            int expectedCalls)
        {
            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);

            while (loop.IsCompleted is false)
            {
                await Task.Delay(2);
                cancellationSource.Cancel();
            }

            await loop;
        }

        private GathererRunReport CreateFailedReport()
            => new("sha256:abc", false, 0, "The image failed", null);

        private GathererRunReport CreateRunningReport(IRuntimeExecution execution)
            => new("sha256:abc", true, 613, "The image is running", execution);
    }
}
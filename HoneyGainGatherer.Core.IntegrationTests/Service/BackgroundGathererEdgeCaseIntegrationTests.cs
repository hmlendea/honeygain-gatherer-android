using System;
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
    /// Exercises background-gatherer failure, cancellation, and disposal edge cases.
    /// </summary>
    [TestFixture]
    public sealed class BackgroundGathererEdgeCaseIntegrationTests : IntegrationTestFixture
    {
        private RecordingGathererLog log = null!;
        private StubOrchestratorClient orchestrator = null!;

        [SetUp]
        public void SetUp()
        {
            log = new RecordingGathererLog();
            orchestrator = new StubOrchestratorClient();
        }

        [TearDown]
        public void TearDown() => log = null!;

        [Test]
        public async Task GivenAGathererFailure_WhenTheLoopRuns_ThenTheFailureIsLoggedAndTheNextAttemptIsScheduled()
        {
            FailingImageGatherer gatherer = new(new InvalidOperationException("registry unreachable"));
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMinutes(3));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilFailedAsync(background, gatherer, 1, cancellationSource);

            Assert.Multiple(() =>
            {
                Assert.That(log.Entries.Any(entry => entry.Exception is InvalidOperationException), Is.True);
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("Retrying in 3 minutes", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenAGathererFailure_WhenTheLoopRuns_ThenTheLoopRepeatsInsteadOfEnding()
        {
            FailingImageGatherer gatherer = new(new InvalidOperationException("registry unreachable"));
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilFailedAsync(background, gatherer, 3, cancellationSource);

            Assert.That(gatherer.CallCount, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public async Task GivenAFailedRun_WhenTheLoopReports_ThenBothTheFailureAndTheRetryIntervalAreLogged()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport(), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMinutes(3));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCalledAsync(background, gatherer, 2, cancellationSource);

            Assert.Multiple(() =>
            {
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("The image failed", StringComparison.Ordinal)), Is.True);
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("Retrying in 3 minutes", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenAFailedRun_WhenTheLoopReports_ThenTheDigestIsAttachedToTheFailure()
        {
            SequenceImageGatherer gatherer = new(BuildReport("sha256:abc", null), BuildReport("sha256:abc", null));
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCalledAsync(background, gatherer, 1, cancellationSource);

            Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "Digest") == "sha256:abc"), Is.True);
        }

        [Test]
        public async Task GivenARunningImage_WhenTheLoopReportsProgress_ThenTheDigestIsAttachedToTheRunningStep()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(BuildReport("sha256:running", execution));
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "Digest") == "sha256:running"), Is.True);
        }

        [Test]
        public async Task GivenARunningImageThatTerminatesWithAZeroExit_WhenTheLoopObserves_ThenTheRestartIsLogged()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(BuildReport("sha256:abc", execution), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            execution.EmitTermination();
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(log.Entries.Any(entry => entry.Message.Contains("exited with code 0", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public async Task GivenARunningImage_WhenTheLoopEndsByCancellation_ThenTheExecutionIsDisposed()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(BuildReport("sha256:abc", execution));
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(execution.IsDisposed, Is.True);
        }

        [Test]
        public async Task GivenARunningImage_WhenCancellationOccursBeforeTermination_ThenTheLoopDoesNotRestart()
        {
            StubRuntimeExecution execution = new(false, 0);
            SequenceImageGatherer gatherer = new(BuildReport("sha256:abc", execution), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);
            await Task.Delay(20);
            cancellationSource.Cancel();
            await loop;

            Assert.That(gatherer.CallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenAFailedRunAndAFixedRetryInterval_WhenTheLoopReports_ThenTheIntervalMatchesTheConstructorValue()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport(), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMinutes(7));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCalledAsync(background, gatherer, 1, cancellationSource);

            Assert.That(
                log.Entries.Any(entry => GetDetailValue(entry, "RetryMinutes") == 7d.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                Is.True);
        }

        [Test]
        public void GivenASubMinuteRetryInterval_WhenConstructing_ThenTheIntervalIsAccepted()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport());

            Assert.That(
                () => new BackgroundGatherer(gatherer, orchestrator, log, TimeSpan.FromSeconds(30)),
                Throws.Nothing);
        }

        [Test]
        public async Task GivenAFailedRun_WhenTheLoopRetries_ThenTheAccountIsRetrievedForEveryAttempt()
        {
            SequenceImageGatherer gatherer = new(CreateFailedReport(), CreateFailedReport(), CreateFailedReport());
            BackgroundGatherer background = new(gatherer, orchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilCalledAsync(background, gatherer, 3, cancellationSource);

            Assert.Multiple(() =>
            {
                Assert.That(gatherer.CallCount, Is.GreaterThanOrEqualTo(3));
                Assert.That(orchestrator.CallCount, Is.EqualTo(gatherer.CallCount));
            });
        }

        [Test]
        public async Task GivenAnOrchestratorFailure_WhenTheLoopRuns_ThenTheAttemptIsRetried()
        {
            FailingOrchestratorClient failingOrchestrator = new(new InvalidOperationException("orchestrator unreachable"));
            SequenceImageGatherer gatherer = new(CreateFailedReport());
            BackgroundGatherer background = new(gatherer, failingOrchestrator, log, TimeSpan.FromMilliseconds(1));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilOrchestratorCalledAsync(background, failingOrchestrator, 3, cancellationSource);

            Assert.Multiple(() =>
            {
                Assert.That(failingOrchestrator.CallCount, Is.GreaterThanOrEqualTo(3));
                Assert.That(gatherer.CallCount, Is.Zero);
            });
        }

        [Test]
        public async Task GivenAnOrchestratorFailure_WhenTheLoopRetries_ThenTheFailureIsLoggedWithTheRetryInterval()
        {
            FailingOrchestratorClient failingOrchestrator = new(new InvalidOperationException("orchestrator unreachable"));
            BackgroundGatherer background = new(
                new SequenceImageGatherer(CreateFailedReport()),
                failingOrchestrator,
                log,
                TimeSpan.FromMinutes(3));

            using CancellationTokenSource cancellationSource = new();

            await RunUntilOrchestratorCalledAsync(background, failingOrchestrator, 1, cancellationSource);

            Assert.Multiple(() =>
            {
                Assert.That(log.Entries.Any(entry => entry.Exception is InvalidOperationException), Is.True);
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("Retrying in 3 minutes", StringComparison.Ordinal)), Is.True);
            });
        }

        private static async Task RunUntilCalledAsync(
            BackgroundGatherer background,
            SequenceImageGatherer gatherer,
            int requiredCalls,
            CancellationTokenSource cancellationSource)
        {
            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);

            for (int attempt = 0;
                attempt < 500 && loop.IsCompleted is false && gatherer.CallCount < requiredCalls;
                attempt++)
            {
                await Task.Delay(2).ConfigureAwait(false);
            }

            cancellationSource.Cancel();
            await loop.ConfigureAwait(false);
        }

        private static async Task RunUntilFailedAsync(
            BackgroundGatherer background,
            FailingImageGatherer gatherer,
            int requiredCalls,
            CancellationTokenSource cancellationSource)
        {
            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);

            for (int attempt = 0;
                attempt < 500 && loop.IsCompleted is false && gatherer.CallCount < requiredCalls;
                attempt++)
            {
                await Task.Delay(2).ConfigureAwait(false);
            }

            cancellationSource.Cancel();
            await loop.ConfigureAwait(false);
        }

        private static async Task RunUntilOrchestratorCalledAsync(
            BackgroundGatherer background,
            FailingOrchestratorClient orchestratorClient,
            int requiredCalls,
            CancellationTokenSource cancellationSource)
        {
            Task loop = background.RunContinuouslyAsync(ValidSettings, cancellationSource.Token);

            for (int attempt = 0;
                attempt < 500 && loop.IsCompleted is false && orchestratorClient.CallCount < requiredCalls;
                attempt++)
            {
                await Task.Delay(2).ConfigureAwait(false);
            }

            cancellationSource.Cancel();
            await loop.ConfigureAwait(false);
        }

        private static GathererRunReport CreateFailedReport()
            => new("sha256:abc", false, 0, "The image failed", null);

        private static GathererRunReport BuildReport(string digest, IRuntimeExecution? execution)
            => new(digest, true, 613, "The image is running", execution);
    }
}
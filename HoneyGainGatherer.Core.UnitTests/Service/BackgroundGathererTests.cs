using System;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Service
{
    /// <summary>
    /// Verifies the retry loop of the background gatherer.
    /// </summary>
    [TestFixture]
    public sealed class BackgroundGathererTests
    {
        private static readonly TimeSpan FastRetry = TimeSpan.FromMilliseconds(20);

        [Test]
        public async Task GivenAReportWithAStartedImage_WhenRunning_ThenTheExecutionIsDisposedOnCancellation()
        {
            StubRuntimeExecution execution = new();
            StubImageGatherer gatherer = new(CreateReport(execution));
            BackgroundGatherer background = CreateBackgroundGatherer(gatherer, FastRetry);

            using CancellationTokenSource source = new();
            gatherer.OnRunCompleted = source.Cancel;

            await background.RunContinuouslyAsync(ValidSettings(), source.Token);

            Assert.Multiple(() =>
            {
                Assert.That(gatherer.RunCount, Is.EqualTo(1));
                Assert.That(execution.WasDisposed, Is.True);
            });
        }

        [Test]
        public async Task GivenAReportWithoutAStartedImage_WhenRunning_ThenTheRetryMessageUsesTheConfiguredInterval()
        {
            StubImageGatherer gatherer = new(CreateReport(null));
            RecordingGathererLog log = new();
            BackgroundGatherer background = CreateBackgroundGatherer(gatherer, TimeSpan.FromMinutes(13), log);

            using CancellationTokenSource source = new();
            gatherer.OnRunCompleted = source.Cancel;

            await background.RunContinuouslyAsync(ValidSettings(), source.Token);

            Assert.Multiple(() =>
            {
                Assert.That(gatherer.RunCount, Is.EqualTo(1));
                Assert.That(log.Messages, Has.Some.Contains("13"));
            });
        }

        [Test]
        public async Task GivenAFailedAttempt_WhenRunning_ThenTheLoopRetriesTheRun()
        {
            StubImageGatherer gatherer = new(CreateReport(new StubRuntimeExecution()), CreateReport(null));
            RecordingGathererLog log = new();
            BackgroundGatherer background = CreateBackgroundGatherer(gatherer, FastRetry, log);

            using CancellationTokenSource source = new();
            gatherer.FailureToThrow = new InvalidOperationException("boom");
            gatherer.OnRunCompleted = () =>
            {
                if (gatherer.RunCount >= 2)
                {
                    source.Cancel();
                }
            };

            await background.RunContinuouslyAsync(ValidSettings(), source.Token);

            Assert.Multiple(() =>
            {
                Assert.That(gatherer.RunCount, Is.EqualTo(2));
                Assert.That(log.Messages, Has.Some.Contains("next attempt"));
            });
        }

        [Test]
        public async Task GivenACancelledTokenBeforeTheRun_WhenRunning_ThenNothingIsAttempted()
        {
            StubImageGatherer gatherer = new(CreateReport(new StubRuntimeExecution()));
            BackgroundGatherer background = CreateBackgroundGatherer(gatherer, FastRetry);

            using CancellationTokenSource source = new();
            source.Cancel();

            await background.RunContinuouslyAsync(ValidSettings(), source.Token);

            Assert.That(gatherer.RunCount, Is.Zero);
        }

        [Test]
        public async Task GivenARetry_WhenRunning_ThenAFreshAccountIsRequestedForEveryAttempt()
        {
            StubImageGatherer gatherer = new(CreateReport(null), CreateReport(new StubRuntimeExecution()));
            StubOrchestratorClient orchestrator = new(
                new AccountCredentials("elodia@example.com", "P@ssw0rd!"),
                new AccountCredentials("solaire@example.org", "NucileRullz!"));
            BackgroundGatherer background = new(gatherer, orchestrator, new RecordingGathererLog(), FastRetry);

            using CancellationTokenSource source = new();
            gatherer.OnRunCompleted = () =>
            {
                if (gatherer.RunCount >= 2)
                {
                    source.Cancel();
                }
            };

            GathererSettings settings = ValidSettings();

            await background.RunContinuouslyAsync(settings, source.Token);

            Assert.Multiple(() =>
            {
                Assert.That(orchestrator.RequestCount, Is.EqualTo(2));
                Assert.That(gatherer.ObservedEmailAddresses, Does.Contain("elodia@example.com"));
                Assert.That(gatherer.ObservedEmailAddresses, Does.Contain("solaire@example.org"));
                Assert.That(settings.EmailAddress, Is.EqualTo("solaire@example.org"));
            });
        }

        [Test]
        public void GivenARejectedRetryInterval_WhenConstructing_ThenAnArgumentOutOfRangeExceptionIsThrown()
        {
            StubImageGatherer gatherer = new(CreateReport(new StubRuntimeExecution()));

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new BackgroundGatherer(gatherer, new StubOrchestratorClient(), new RecordingGathererLog(), TimeSpan.Zero),
                    Throws.TypeOf<ArgumentOutOfRangeException>());
                Assert.That(
                    () => new BackgroundGatherer(gatherer, new StubOrchestratorClient(), new RecordingGathererLog(), TimeSpan.FromMinutes(-1)),
                    Throws.TypeOf<ArgumentOutOfRangeException>());
            });
        }

        [Test]
        public void GivenMissingDependencies_WhenConstructing_ThenEveryArgumentIsValidated()
        {
            StubImageGatherer gatherer = new(CreateReport(new StubRuntimeExecution()));

            Assert.Multiple(() =>
            {
                Assert.That(() => new BackgroundGatherer(null!, new StubOrchestratorClient(), new RecordingGathererLog(), FastRetry), Throws.ArgumentNullException);
                Assert.That(() => new BackgroundGatherer(gatherer, null!, new RecordingGathererLog(), FastRetry), Throws.ArgumentNullException);
                Assert.That(() => new BackgroundGatherer(gatherer, new StubOrchestratorClient(), null!, FastRetry), Throws.ArgumentNullException);
            });
        }

        [Test]
        public void GivenMissingSettings_WhenRunning_ThenAnArgumentNullExceptionIsThrown()
        {
            BackgroundGatherer background = CreateBackgroundGatherer(new StubImageGatherer(CreateReport(new StubRuntimeExecution())), FastRetry);

            Assert.That(
                async () => await background.RunContinuouslyAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);
        }

        private static BackgroundGatherer CreateBackgroundGatherer(
            IImageGatherer gatherer,
            TimeSpan retryInterval,
            RecordingGathererLog? log = null)
            => new(
                gatherer,
                new StubOrchestratorClient(new AccountCredentials("elodia@example.com", "P@ssw0rd!")),
                log ?? new RecordingGathererLog(),
                retryInterval);

        private static GathererRunReport CreateReport(IRuntimeExecution? execution)
            => new("sha256:abc", true, 613, "The image is running.", execution);

        private static GathererSettings ValidSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };
    }
}

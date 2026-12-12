using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Service
{
    /// <summary>
    /// Verifies the orchestration and the persistence decisions of the image gatherer.
    /// </summary>
    [TestFixture]
    public sealed class ImageGathererTests
    {
        private const string Digest =
            "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private static readonly TimeSpan StartupWindow = TimeSpan.FromMilliseconds(250);

        private string baseDirectory = string.Empty;

        [SetUp]
        public void SetUp()
            => baseDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(baseDirectory))
            {
                Directory.Delete(baseDirectory, true);
            }
        }

        [Test]
        public async Task GivenAFreshImage_WhenRunning_ThenTheLayersAreDownloadedAndStarted()
        {
            StubRegistryClient registry = new(Digest, [new ImageLayer { Digest = "sha256:a", MediaType = "application/vnd.oci.image.layer.v1.tar+gzip", Size = 10 }]);
            RecordingImageExtractor extractor = new(613);
            StubRuntimeExecutor executor = new(new StubRuntimeExecution { WaitForStartupResult = false });
            GathererPaths paths = new(baseDirectory);
            RecordingGathererLog log = new();

            ImageGatherer gatherer = CreateGatherer(registry, extractor, executor, paths, log);

            GathererRunReport report = await gatherer.RunAsync(ValidSettings(), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.IsUpdate, Is.True);
                Assert.That(report.ExtractedBytes, Is.EqualTo(613));
                Assert.That(report.ImageDigest, Is.EqualTo(Digest));
                Assert.That(report.Execution, Is.Not.Null);
                Assert.That(extractor.CallCount, Is.EqualTo(1));
                Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.True);
            });
        }

        [Test]
        public async Task GivenAnAlreadyExtractedImage_WhenRunning_ThenTheDownloadIsSkipped()
        {
            StubRegistryClient registry = new(Digest, []);
            RecordingImageExtractor extractor = new(613);
            StubRuntimeExecutor executor = new(new StubRuntimeExecution { WaitForStartupResult = false });
            GathererPaths paths = new(baseDirectory);

            string runtimeRoot = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", Digest));
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "app"));
            File.WriteAllText(Path.Combine(runtimeRoot, "app", "honeygain"), "binary");

            ImageGatherer gatherer = CreateGatherer(registry, extractor, executor, paths, new RecordingGathererLog());

            GathererRunReport report = await gatherer.RunAsync(ValidSettings(), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.IsUpdate, Is.False);
                Assert.That(report.ExtractedBytes, Is.Zero);
                Assert.That(extractor.CallCount, Is.Zero);
            });
        }

        [Test]
        public async Task GivenAnImageThatFailsAtStartup_WhenRunning_ThenNoExecutionIsReported()
        {
            StubRegistryClient registry = new(Digest, []);
            GathererPaths paths = new(baseDirectory);
            EnsureExtracted(paths);

            StubRuntimeExecution execution = new()
            {
                WaitForStartupResult = true,
                ExitCode = 613
            };
            StubRuntimeExecutor executor = new(execution);
            RecordingGathererLog log = new();

            ImageGatherer gatherer = CreateGatherer(registry, new RecordingImageExtractor(0), executor, paths, log);

            GathererRunReport report = await gatherer.RunAsync(ValidSettings(), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(report.Execution, Is.Null);
                Assert.That(report.Message, Does.Contain("613"));
                Assert.That(execution.WasDisposed, Is.True);
                Assert.That(log.Messages, Has.Some.Contains("613"));
            });
        }

        [Test]
        public async Task GivenSeveralSupersededImages_WhenRunning_ThenOnlyTheLatestIsRetained()
        {
            GathererPaths paths = new(baseDirectory);
            EnsureExtracted(paths, "sha256:bbbb");

            StubRegistryClient registry = new(Digest, []);
            StubRuntimeExecutor executor = new(new StubRuntimeExecution { WaitForStartupResult = false });

            ImageGatherer gatherer = CreateGatherer(registry, new RecordingImageExtractor(0), executor, paths, new RecordingGathererLog());

            await gatherer.RunAsync(ValidSettings(), CancellationToken.None);

            string label = string.Concat("linux-arm64-", Digest.Replace("sha256:", string.Empty, StringComparison.Ordinal));
            List<LocalImage> images = [.. new LocalImageInventory(paths).GetAll()];

            Assert.Multiple(() =>
            {
                Assert.That(images, Has.Count.EqualTo(1));
                Assert.That(images[0].Label, Is.EqualTo(label));
            });
        }

        [Test]
        public void GivenInvalidSettings_WhenRunning_ThenAnArgumentExceptionIsThrown()
        {
            StubRegistryClient registry = new(Digest, []);
            GathererPaths paths = new(baseDirectory);

            ImageGatherer gatherer = CreateGatherer(
                registry,
                new RecordingImageExtractor(0),
                new StubRuntimeExecutor(new StubRuntimeExecution()),
                paths,
                new RecordingGathererLog());

            GathererSettings settings = ValidSettings();
            settings.DeviceName = string.Empty;

            Assert.That(
                async () => await gatherer.RunAsync(settings, CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenMissingSettings_WhenRunning_ThenAnArgumentNullExceptionIsThrown()
        {
            ImageGatherer gatherer = CreateGatherer(
                new StubRegistryClient(Digest, []),
                new RecordingImageExtractor(0),
                new StubRuntimeExecutor(new StubRuntimeExecution()),
                new GathererPaths(baseDirectory),
                new RecordingGathererLog());

            Assert.That(
                async () => await gatherer.RunAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);
        }

        [Test]
        public void GivenMissingDependencies_WhenConstructing_ThenEveryArgumentIsValidated()
        {
            StubRegistryClient registry = new(Digest, []);
            RecordingImageExtractor extractor = new(0);
            StubRuntimeExecutor executor = new(new StubRuntimeExecution());
            GathererPaths paths = new(baseDirectory);

            Assert.Multiple(() =>
            {
                Assert.That(() => new ImageGatherer(null!, extractor, executor, new RecordingGathererLog(), paths, ArmPlatform, StartupWindow), Throws.ArgumentNullException);
                Assert.That(() => new ImageGatherer(registry, null!, executor, new RecordingGathererLog(), paths, ArmPlatform, StartupWindow), Throws.ArgumentNullException);
                Assert.That(() => new ImageGatherer(registry, extractor, null!, new RecordingGathererLog(), paths, ArmPlatform, StartupWindow), Throws.ArgumentNullException);
                Assert.That(() => new ImageGatherer(registry, extractor, executor, null!, paths, ArmPlatform, StartupWindow), Throws.ArgumentNullException);
                Assert.That(() => new ImageGatherer(registry, extractor, executor, new RecordingGathererLog(), null!, ArmPlatform, StartupWindow), Throws.ArgumentNullException);
                Assert.That(() => new ImageGatherer(registry, extractor, executor, new RecordingGathererLog(), paths, null!, StartupWindow), Throws.ArgumentNullException);
            });
        }

        private static GathererSettings ValidSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                EmailAddress = "elodia@example.com",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com",
                Password = "P@ssw0rd!"
            };

        private static RuntimePlatform ArmPlatform
            => RuntimePlatform.FromArchitecture("arm64");

        private static ImageGatherer CreateGatherer(
            IRegistryClient registry,
            IImageExtractor extractor,
            IRuntimeExecutor executor,
            IGathererPaths paths,
            HoneyGainGatherer.Core.Logging.IGathererLog log)
            => new(registry, extractor, executor, log, paths, ArmPlatform, StartupWindow);

        private static void EnsureExtracted(IGathererPaths paths, string digest = Digest)
        {
            string runtimeRoot = GathererPaths.GetRuntimeRoot(
                paths.GetImageDirectory("linux-arm64", digest));
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "app"));
            File.WriteAllText(Path.Combine(runtimeRoot, "app", "honeygain"), "binary");
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises additional image gatherer layer, persistence, and startup edge cases.
    /// </summary>
    [TestFixture]
    public sealed class ImageGathererEdgeCaseIntegrationTests : IntegrationTestFixture
    {
        private const string Digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private TemporaryDirectory directory = null!;
        private GathererPaths paths = null!;
        private RecordingGathererLog log = null!;
        private StubRegistryClient registry = null!;
        private RecordingImageExtractor extractor = null!;
        private StubRuntimeExecutor executor = null!;
        private ImageGatherer gatherer = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            paths = new GathererPaths(directory.Path);
            log = new RecordingGathererLog();
            registry = new StubRegistryClient(
                "anonymous-token",
                CreateManifest(Digest, CreateManifestPayload(("sha256:layer", "application/vnd.oci.image.layer.v1.tar+gzip", 613))),
                [1, 2, 3]);
            extractor = new RecordingImageExtractor("app/honeygain", 613, null, int.MaxValue, null);
            executor = new StubRuntimeExecutor(false, 0, null);
            gatherer = CreateGatherer();
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenARegistryToken_WhenRunning_ThenTheTokenIsUsedForManifestAndLayerRequests()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(registry.TokenRequestCount, Is.EqualTo(1));
                Assert.That(registry.ManifestResolutionCount, Is.EqualTo(1));
                Assert.That(registry.LayerOpenCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenAGzipLayer_WhenRunning_ThenTheExtractorReceivesTheGzipFlag()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(extractor.Calls.Single().IsGzipCompressed, Is.True);
        }

        [Test]
        public async Task GivenAnUncompressedOciLayer_WhenRunning_ThenTheExtractorReceivesTheUncompressedFlag()
        {
            registry = CreateRegistry(CreateManifestPayload(("sha256:layer", "application/vnd.oci.image.layer.v1.tar", 613)));
            gatherer = CreateGatherer();

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(extractor.Calls.Single().IsGzipCompressed, Is.False);
        }

        [Test]
        public async Task GivenAnUncompressedDockerLayer_WhenRunning_ThenTheLayerIsExtracted()
        {
            registry = CreateRegistry(CreateManifestPayload(("sha256:layer", "application/vnd.docker.image.rootfs.diff.tar", 613)));
            gatherer = CreateGatherer();

            GathererRunReport report = await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(report.ExtractedBytes, Is.EqualTo(613));
        }

        [Test]
        public async Task GivenAConfigLayerBetweenImageLayers_WhenRunning_ThenTheConfigLayerIsSkipped()
        {
            registry = CreateRegistry(
                "{\"schemaVersion\":2,\"layers\":[" +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:first\",\"size\":10}," +
                "{\"mediaType\":\"application/vnd.oci.image.config.v1+json\",\"digest\":\"sha256:config\",\"size\":20}," +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:last\",\"size\":30}]}" );
            gatherer = CreateGatherer();

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(registry.LayerOpenCount, Is.EqualTo(2));
                Assert.That(extractor.ExtractionCount, Is.EqualTo(2));
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("Downloading layer 3", StringComparison.Ordinal)), Is.True);
            });
        }

        [Test]
        public async Task GivenSeveralExtractableLayers_WhenRunning_ThenTheReportedBytesAreSummed()
        {
            registry = CreateRegistry(
                "{\"schemaVersion\":2,\"layers\":[" +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:first\",\"size\":10}," +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:last\",\"size\":30}]}" );
            gatherer = CreateGatherer();

            GathererRunReport report = await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(report.ExtractedBytes, Is.EqualTo(1226));
        }

        [Test]
        public async Task GivenSeveralExtractableLayers_WhenRunning_ThenEveryLayerSizeAndRootAreForwarded()
        {
            registry = CreateRegistry(
                "{\"schemaVersion\":2,\"layers\":[" +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:first\",\"size\":10}," +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar\",\"digest\":\"sha256:last\",\"size\":30}]}" );
            gatherer = CreateGatherer();

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(extractor.Calls[0].CompressedSize, Is.EqualTo(10));
                Assert.That(extractor.Calls[1].CompressedSize, Is.EqualTo(30));
                Assert.That(extractor.Calls[0].RuntimeRoot, Is.EqualTo(extractor.Calls[1].RuntimeRoot));
            });
        }

        [Test]
        public async Task GivenAStartupFailure_WhenRunning_ThenTheExecutionIsDisposed()
        {
            executor = new StubRuntimeExecutor(true, 613, null);
            gatherer = CreateGatherer();

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(executor.LastExecution!.IsDisposed, Is.True);
        }

        [Test]
        public async Task GivenAStartupFailure_WhenRunning_ThenTheActivePointerStillTargetsThePreparedImage()
        {
            executor = new StubRuntimeExecutor(true, 613, null);
            gatherer = CreateGatherer();

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(File.ReadAllText(paths.CurrentImagePointerPath), Is.EqualTo(paths.GetImageDirectory(PlatformLabel, Digest)));
        }

        [Test]
        public async Task GivenAnExistingImage_WhenRunning_ThenTheRuntimeExecutorStillReceivesCredentials()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(executor.LastPlan!.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(executor.LastPlan!.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));
                Assert.That(executor.LastPlan!.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenARegistryFailureBeforeExtraction_WhenRunning_ThenNoImageDirectoryIsCreated()
        {
            registry.TokenFailure = new InvalidOperationException("token failure");

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());

            Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
            Assert.That(Directory.GetDirectories(paths.ImagesDirectory), Is.Empty);
        }

        [Test]
        public void GivenAManifestWithNoLayers_WhenRunning_ThenTheEntryPointFailureIsReported()
        {
            registry = CreateRegistry("{\"schemaVersion\":2,\"layers\":[]}");
            gatherer = CreateGatherer();

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenACancelledTokenBeforeTheRegistryCall_WhenRunning_ThenTheRegistryIsNotContacted()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());

            Assert.That(registry.TokenRequestCount, Is.Zero);
        }

        [Test]
        public async Task GivenAProgressSubscriber_WhenRunning_ThenEachProgressMessageIsAlsoLogged()
        {
            int progressCount = 0;
            log.ProgressChanged += (sender, progress) => progressCount++;

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(progressCount, Is.EqualTo(log.Entries.Count(entry => entry.Operation.Name is "ImageResolution" or "ImageDownload" or "ImageExecution")));
        }

        [Test]
        public async Task GivenAnImageWithAnOlderVersion_WhenRunning_ThenTheOlderVersionIsPrunedAfterTheNewVersionStarts()
        {
            string previous = paths.GetImageDirectory(PlatformLabel, "sha256:old");
            Directory.CreateDirectory(Path.Combine(previous, "rootfs", "app"));
            File.WriteAllText(Path.Combine(previous, "rootfs", "app", "honeygain"), "old");

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(Directory.Exists(previous), Is.False);
        }

        private ImageGatherer CreateGatherer()
            => new(
                registry,
                extractor,
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private StubRegistryClient CreateRegistry(string payload)
            => new("anonymous-token", CreateManifest(Digest, payload), [1, 2, 3]);

        private static string CreateManifestPayload(params (string Digest, string MediaType, long Size)[] layers)
        {
            string[] entries = layers
                .Select(layer => string.Concat(
                    "{\"mediaType\":\"",
                    layer.MediaType,
                    "\",\"digest\":\"",
                    layer.Digest,
                    "\",\"size\":",
                    layer.Size,
                    "}"))
                .ToArray();

            return string.Concat("{\"schemaVersion\":2,\"layers\":[", string.Join(',', entries), "]}");
        }
    }
}
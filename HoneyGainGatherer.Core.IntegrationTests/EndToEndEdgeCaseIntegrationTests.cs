using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests
{
    /// <summary>
    /// Exercises additional whole-pipeline scenarios with the real HTTP client, extractor, and file system.
    /// </summary>
    [TestFixture]
    public sealed class EndToEndEdgeCaseIntegrationTests : IntegrationTestFixture
    {
        private const string ManifestDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string LayerDigest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";
        private const string SecondLayerDigest = "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private TemporaryDirectory directory = null!;
        private RegistryHttpHandler handler = null!;
        private System.Net.Http.HttpClient httpClient = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            handler = new RegistryHttpHandler();
            httpClient = new System.Net.Http.HttpClient(handler);
        }

        [TearDown]
        public void TearDown()
        {
            httpClient.Dispose();
            directory.Dispose();
        }

        [Test]
        public async Task GivenAWholePipeline_WhenRunning_ThenTheActivePointerMatchesTheExtractedDirectory()
        {
            ArrangeRegistry(TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                File.ReadAllText(paths.CurrentImagePointerPath),
                Is.EqualTo(paths.GetImageDirectory(PlatformLabel, ManifestDigest)));
        }

        [Test]
        public async Task GivenAWholePipeline_WhenRunning_ThenThePointerIsTheOnlyFileInTheImagesDirectory()
        {
            ArrangeRegistry(TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.GetFiles(paths.ImagesDirectory), Is.EqualTo(new[] { paths.CurrentImagePointerPath }));
                Assert.That(Directory.GetDirectories(paths.ImagesDirectory), Has.Length.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenAMultiLayerImage_WhenRunning_ThenEveryLayerByteRangeIsRequestedFromTheRegistry()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip"), (SecondLayerDigest, 200, "application/vnd.oci.image.layer.v1.tar")));
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            handler.AddBlob(SecondLayerDigest, TarLayerFactory.CreateTar(("etc/issue", "linux")));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests.Any(request => request.PathAndQuery.EndsWith(LayerDigest)), Is.True);
                Assert.That(handler.Requests.Any(request => request.PathAndQuery.EndsWith(SecondLayerDigest)), Is.True);
            });
        }

        [Test]
        public async Task GivenAnImageWithSeveralFilesAcrossSeveralLayers_WhenRunning_ThenTheRootHoldsEveryFile()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip"), (SecondLayerDigest, 200, "application/vnd.oci.image.layer.v1.tar")));
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary"), ("usr/bin/tool", "#!/bin/sh")));
            handler.AddBlob(SecondLayerDigest, TarLayerFactory.CreateTar(("etc/issue", "linux"), ("etc/hostname", "device")));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            string root = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest));

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(root, "app", "honeygain")), Is.True);
                Assert.That(File.Exists(Path.Combine(root, "usr", "bin", "tool")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(root, "etc", "issue")), Is.EqualTo("linux"));
                Assert.That(File.ReadAllText(Path.Combine(root, "etc", "hostname")), Is.EqualTo("device"));
            });
        }

        [Test]
        public async Task GivenAManifestListWithSeveralPlatforms_WhenRunning_ThenTheArmEntriesAreExtracted()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateMultiPlatformManifestList());
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.AddManifest(SecondLayerDigest, CreatePlatformManifest((SecondLayerDigest, 200, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            string root = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest));

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(root, "app", "honeygain")), Is.True);
                Assert.That(handler.Requests.Any(request => request.PathAndQuery.Contains(SecondLayerDigest, StringComparison.Ordinal)), Is.False);
            });
        }

        [Test]
        public async Task GivenASecondRunWithANewDigest_WhenRunning_ThenTheNewImageReplacesTheOldOne()
        {
            ArrangeRegistry(TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            handler.AddManifest("latest", CreateManifestList("linux", "arm64", SecondLayerDigest));
            handler.AddManifest(SecondLayerDigest, CreatePlatformManifest((SecondLayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.AddBlob(SecondLayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary-2")));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(paths.GetImageDirectory(PlatformLabel, ManifestDigest)), Is.False);
                Assert.That(Directory.Exists(paths.GetImageDirectory(PlatformLabel, SecondLayerDigest)), Is.True);
            });
        }

        [Test]
        public async Task GivenAProgressSubscriber_WhenRunningTheWholePipeline_ThenTheFirstStepResolvesAndTheLastRuns()
        {
            ArrangeRegistry(TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            GathererPaths paths = new(directory.Path);
            RecordingGathererLog log = new();
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null), log);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(log.ProgressReports[0].Message, Does.Contain("Resolving"));
                Assert.That(log.ProgressReports[^1].Message, Does.Contain("Running the image"));
            });
        }

        [Test]
        public async Task GivenAnExtractorFailureInTheWholePipeline_WhenRunning_ThenTheExtractionFailurePropagates()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("../escaped", "malicious")));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenARegistryThatReturnsAnEmptyToken_WhenRunningTheWholePipeline_ThenTheFailurePropagates()
        {
            handler.TokenPayload = "{ \"token\": \"\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public void GivenABlobStatusOfNotFound_WhenRunningTheWholePipeline_ThenTheExtractionFails()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.BlobStatus = HttpStatusCode.NotFound;

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());
        }

        [Test]
        public async Task GivenAWholePipelineWithARealExtractor_WhenRunning_ThenTheEntryPointIsMarkedExecutableAware()
        {
            ArrangeRegistry(TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            string entrypoint = Path.Combine(
                GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, ManifestDigest)),
                "app",
                "honeygain");

            Assert.That(new FileInfo(entrypoint).Length, Is.GreaterThan(0));
        }

        [Test]
        public async Task GivenAMultiLayerPipeline_WhenRunning_ThenTheRequestOrderIsTokenManifestManifestBlobs()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, 100, "application/vnd.oci.image.layer.v1.tar+gzip")));
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));

            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths, new StubRuntimeExecutor(false, 0, null));

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests[0].PathAndQuery, Does.StartWith("/token"));
                Assert.That(handler.Requests[1].PathAndQuery, Does.Contain("/manifests/latest"));
                Assert.That(handler.Requests[2].PathAndQuery, Does.Contain(string.Concat("/manifests/", ManifestDigest)));
                Assert.That(handler.Requests[3].PathAndQuery, Does.Contain(string.Concat("/blobs/", LayerDigest)));
            });
        }

        private ImageGatherer CreateGatherer(GathererPaths paths, StubRuntimeExecutor executor)
            => CreateGatherer(paths, executor, new RecordingGathererLog());

        private ImageGatherer CreateGatherer(GathererPaths paths, StubRuntimeExecutor executor, RecordingGathererLog log)
            => new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                executor,
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private void ArrangeRegistry(byte[] layer, string mediaType = "application/vnd.oci.image.layer.v1.tar+gzip")
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.AddManifest("latest", CreateManifestList("linux", "arm64", ManifestDigest));
            handler.AddManifest(ManifestDigest, CreatePlatformManifest((LayerDigest, layer.Length, mediaType)));
            handler.AddBlob(LayerDigest, layer);
        }

        private static string CreateManifestList(string operatingSystem, string architecture, string digest)
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{digest}}",
                      "platform": { "architecture": "{{architecture}}", "os": "{{operatingSystem}}" }
                    }
                  ]
                }
                """;

        private static string CreateMultiPlatformManifestList()
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{SecondLayerDigest}}",
                      "platform": { "architecture": "amd64", "os": "linux" }
                    },
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{ManifestDigest}}",
                      "platform": { "architecture": "arm64", "os": "linux" }
                    }
                  ]
                }
                """;

        private static string CreatePlatformManifest(params (string Digest, long Size, string MediaType)[] layers)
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
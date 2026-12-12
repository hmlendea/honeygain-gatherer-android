using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests
{
    /// <summary>
    /// Exercises complete pipeline failure paths and their filesystem side effects.
    /// </summary>
    [TestFixture]
    public sealed class EndToEndFailureIntegrationTests : IntegrationTestFixture
    {
        private const string Digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string LayerDigest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";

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
        public void GivenARegistryManifestFailure_WhenRunning_ThenNoImageDirectoryIsCreated()
        {
            ArrangeRegistry();
            handler.ManifestStatus = HttpStatusCode.ServiceUnavailable;
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());

            Assert.That(Directory.GetDirectories(paths.ImagesDirectory), Is.Empty);
        }

        [Test]
        public void GivenARegistryBlobFailure_WhenRunning_ThenThePartialImageDirectoryIsNotActive()
        {
            ArrangeRegistry();
            handler.BlobStatus = HttpStatusCode.ServiceUnavailable;
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());

            Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.False);
        }

        [Test]
        public void GivenAnUnauthorisedTokenResponse_WhenRunning_ThenNoRegistryManifestIsRequested()
        {
            handler.TokenStatus = HttpStatusCode.Unauthorized;
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());

            Assert.That(handler.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void GivenAnEmptyTokenResponse_WhenRunning_ThenNoImageDirectoryIsCreated()
        {
            handler.TokenPayload = "{\"token\":\"\"}";
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.ArgumentException);

            Assert.That(Directory.GetDirectories(paths.ImagesDirectory), Is.Empty);
        }

        [Test]
        public void GivenAnInvalidManifestPayload_WhenRunning_ThenTheImageIsRejectedBeforeExtraction()
        {
            handler.TokenPayload = "{\"token\":\"anonymous-token\"}";
            handler.AddManifest("latest", "{not-json");
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAManifestWithoutLayers_WhenRunning_ThenTheImageIsRejectedBeforeBlobDownload()
        {
            handler.TokenPayload = "{\"token\":\"anonymous-token\"}";
            handler.AddManifest("latest", "{\"schemaVersion\":2,\"layers\":[]}");
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());

            Assert.That(handler.Requests.Exists(request => request.PathAndQuery.Contains("/blobs/")), Is.False);
        }

        [Test]
        public void GivenACancelledToken_WhenRunning_ThenCancellationIsObservedAfterTheRegistryCall()
        {
            ArrangeRegistry();
            GathererPaths paths = new(directory.Path);
            ImageGatherer gatherer = CreateGatherer(paths);
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await gatherer.RunAsync(ValidSettings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());

            Assert.That(handler.Requests, Is.Not.Empty);
        }

        [Test]
        public async Task GivenAValidRegistry_WhenRunning_ThenTheAccessTokenRequestPrecedesAllManifests()
        {
            ArrangeRegistry();
            GathererPaths paths = new(directory.Path);

            await CreateGatherer(paths).RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(handler.Requests[0].PathAndQuery, Does.StartWith("/token"));
        }

        [Test]
        public async Task GivenAValidRegistry_WhenRunning_ThenTheBlobIsRequestedAfterThePlatformManifest()
        {
            ArrangeRegistry();
            GathererPaths paths = new(directory.Path);

            await CreateGatherer(paths).RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests[2].PathAndQuery, Does.Contain(string.Concat("/manifests/", Digest)));
                Assert.That(handler.Requests[3].PathAndQuery, Does.Contain(string.Concat("/blobs/", LayerDigest)));
            });
        }

        [Test]
        public async Task GivenAValidRegistry_WhenRunning_ThenTheRuntimeExecutionIsReturned()
        {
            ArrangeRegistry();
            GathererPaths paths = new(directory.Path);

            GathererRunReport report = await CreateGatherer(paths).RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(report.Execution, Is.Not.Null);
        }

        [Test]
        public async Task GivenAValidRegistry_WhenRunning_ThenTheReportContainsTheResolvedDigest()
        {
            ArrangeRegistry();
            GathererPaths paths = new(directory.Path);

            GathererRunReport report = await CreateGatherer(paths).RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(report.ImageDigest, Is.EqualTo(Digest));
        }

        private ImageGatherer CreateGatherer(GathererPaths paths)
            => new(
                new RegistryClient(httpClient),
                new ImageExtractor(10485760, 1000),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingGathererLog(),
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private void ArrangeRegistry()
        {
            handler.TokenPayload = "{\"token\":\"anonymous-token\"}";
            handler.AddManifest("latest", CreateManifestList());
            handler.AddManifest(Digest, "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"" + LayerDigest + "\",\"size\":100}]}");
            handler.AddBlob(LayerDigest, TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary")));
        }

        private static string CreateManifestList()
            => "{\"schemaVersion\":2,\"manifests\":[{\"digest\":\"" + Digest + "\",\"platform\":{\"architecture\":\"arm64\",\"os\":\"linux\"}}]}";
    }
}

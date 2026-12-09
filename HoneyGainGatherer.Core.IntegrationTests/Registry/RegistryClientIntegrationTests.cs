using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises the registry client over the real HTTP pipeline against a scripted handler.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientIntegrationTests
    {
        private const string PlatformDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string Amd64Digest = "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private RegistryHttpHandler handler = null!;
        private HttpClient httpClient = null!;
        private RegistryClient client = null!;
        private GathererSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new RegistryHttpHandler();
            httpClient = new HttpClient(handler);
            client = new RegistryClient(httpClient);
            settings = new GathererSettings();
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenATokenResponse_WhenRequestingAToken_ThenTheTokenAndScopeAreSent()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";

            string token = await client.RequestAccessTokenAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(token, Is.EqualTo("anonymous-token"));
                Assert.That(handler.Requests.Single().PathAndQuery, Does.Contain("scope=repository:honeygain/honeygain:pull"));
                Assert.That(handler.Requests.Single().PathAndQuery, Does.Contain("service=registry.docker.io"));
            });
        }

        [TestCase("{ \"errors\": [] }")]
        [TestCase("{ \"token\": 613 }")]
        [TestCase("not json")]
        public void GivenAPayloadWithoutAStringToken_WhenRequestingAToken_ThenAnInvalidOperationExceptionIsThrown(string payload)
        {
            handler.TokenPayload = payload;

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenATokenStatusOfUnauthorised_WhenRequestingAToken_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";
            handler.TokenStatus = HttpStatusCode.Unauthorized;

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public void GivenAServerError_WhenRequestingAToken_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.TokenStatus = HttpStatusCode.InternalServerError;

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public void GivenAbsentSettings_WhenRequestingAToken_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                async () => await client.RequestAccessTokenAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);

        [Test]
        public async Task GivenAManifestList_WhenResolving_ThenThePlatformManifestIsDownloadedAndReturned()
        {
            handler.AddManifest(
                settings.ImageTag,
                CreateManifestList("linux", "arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.Reference, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.IsPlatformSpecific, Is.True);
                Assert.That(manifest.Payload, Does.Contain("sha256:layer"));
                Assert.That(handler.Requests.Count, Is.EqualTo(2));
                Assert.That(handler.Requests[1].Authorization, Is.EqualTo("Bearer anonymous-token"));
                Assert.That(handler.Requests[1].Accept, Does.Contain("application/vnd.oci.image.manifest.v1+json"));
            });
        }

        [Test]
        public async Task GivenAManifestList_WhenResolving_ThenTheAcceptHeaderRequestsEveryManifestShape()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            string accept = handler.Requests[0].Accept ?? string.Empty;

            Assert.Multiple(() =>
            {
                Assert.That(accept, Does.Contain("application/vnd.oci.image.index.v1+json"));
                Assert.That(accept, Does.Contain("application/vnd.docker.distribution.manifest.list.v2+json"));
                Assert.That(accept, Does.Contain("application/vnd.docker.distribution.manifest.v2+json"));
            });
        }

        [Test]
        public async Task GivenAPlatformManifestAtTheTag_WhenResolving_ThenTheDigestComesFromTheHeadResponse()
        {
            handler.AddManifest(settings.ImageTag, CreatePlatformManifest(("sha256:layer", 613)));
            handler.HeadDigestHeader = PlatformDigest;

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.IsPlatformSpecific, Is.False);
                Assert.That(manifest.Reference, Is.EqualTo(settings.ImageTag));
            });
        }

        [Test]
        public async Task GivenAPlatformManifestWithoutADigestHeader_WhenResolving_ThenTheTagIsTheDigest()
        {
            handler.AddManifest(settings.ImageTag, CreatePlatformManifest(("sha256:layer", 613)));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.That(manifest.Digest, Is.EqualTo(settings.ImageTag));
        }

        [Test]
        public async Task GivenAManifestListWithSeveralPlatforms_WhenResolving_ThenOnlyTheRequestedArchitectureIsSelected()
        {
            handler.AddManifest(settings.ImageTag, CreateMultiPlatformManifestList());
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:arm", 613)));
            handler.AddManifest(Amd64Digest, CreatePlatformManifest(("sha256:amd", 873)));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.Payload, Does.Contain("sha256:arm"));
                Assert.That(manifest.Payload, Does.Not.Contain("sha256:amd"));
            });
        }

        [TestCase("arm64")]
        [TestCase("ARM64")]
        public void GivenAManifestList_WhenResolvingWithAnyArchitectureCasing_ThenTheLinuxPlatformIsSelected(string architecture)
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("LINUX", "Arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", architecture, CancellationToken.None),
                Throws.Nothing);
        }

        [Test]
        public void GivenAManifestListWithoutTheRequestedArchitecture_WhenResolving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "amd64", Amd64Digest));

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAManifestListWithoutAnOperatingSystem_WhenResolving_ThenTheEntryIsSkipped()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList(string.Empty, "arm64", PlatformDigest));

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAManifestListEntryWithoutADigest_WhenResolving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64", string.Empty));

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAManifestStatusOfNotFound_WhenResolving_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.ManifestStatus = HttpStatusCode.NotFound;

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public void GivenAManifestLargerThanTheLimit_WhenResolving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.AddManifest(settings.ImageTag, CreatePlatformManifest(("sha256:layer", 613)));
            handler.ManifestContentLengthOverride = 4194305;

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAManifestExactlyAtTheLimit_WhenResolving_ThenItIsAccepted()
        {
            string payload = CreateManifestList("linux", "arm64", PlatformDigest);
            handler.AddManifest(settings.ImageTag, payload);
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));
            handler.ManifestContentLengthOverride = 4194304;

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.Nothing);
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankToken_WhenResolving_ThenAnArgumentExceptionIsThrown(string token)
            => Assert.That(
                async () => await client.ResolveManifestAsync(settings, token, "arm64", CancellationToken.None),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankArchitecture_WhenResolving_ThenAnArgumentExceptionIsThrown(string architecture)
            => Assert.That(
                async () => await client.ResolveManifestAsync(settings, "token", architecture, CancellationToken.None),
                Throws.ArgumentException);

        [Test]
        public void GivenAbsentSettings_WhenResolving_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                async () => await client.ResolveManifestAsync(null!, "token", "arm64", CancellationToken.None),
                Throws.ArgumentNullException);

        [Test]
        public async Task GivenABlob_WhenOpeningALayer_ThenTheStreamCarriesTheBlobBytes()
        {
            byte[] blob = [1, 2, 3, 4, 5];
            handler.AddBlob("sha256:layer", blob);

            await using System.IO.Stream stream = await client.OpenLayerAsync(
                settings,
                "anonymous-token",
                "sha256:layer",
                CancellationToken.None);

            using System.IO.MemoryStream copy = new();
            await stream.CopyToAsync(copy);

            Assert.Multiple(() =>
            {
                Assert.That(copy.ToArray(), Is.EqualTo(blob));
                Assert.That(handler.Requests.Single().Authorization, Is.EqualTo("Bearer anonymous-token"));
            });
        }

        [Test]
        public void GivenABlobStatusOfForbidden_WhenOpeningALayer_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.BlobStatus = HttpStatusCode.Forbidden;

            Assert.That(
                async () => await client.OpenLayerAsync(settings, "token", "sha256:layer", CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankDigest_WhenOpeningALayer_ThenAnArgumentExceptionIsThrown(string digest)
            => Assert.That(
                async () => await client.OpenLayerAsync(settings, "token", digest, CancellationToken.None),
                Throws.ArgumentException);

        [Test]
        public void GivenACancelledToken_WhenRequestingAToken_ThenTheCancellationIsObserved()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task GivenAManifestPayload_WhenParsingTheLayers_ThenEveryLayerIsRead()
        {
            string payload = CreatePlatformManifest(("sha256:a", 613), ("sha256:b", 873));

            Assert.That(RegistryClient.ParseLayers(payload).Count(), Is.EqualTo(2));
        }

        [Test]
        public void GivenAbsentHttpClient_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new RegistryClient(null!),
                Throws.ArgumentNullException);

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
                      "digest": "{{Amd64Digest}}",
                      "platform": { "architecture": "amd64", "os": "linux" }
                    },
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{PlatformDigest}}",
                      "platform": { "architecture": "arm64", "os": "linux" }
                    }
                  ]
                }
                """;

        private static string CreatePlatformManifest(params (string Digest, long Size)[] layers)
        {
            string[] entries = layers
                .Select(layer => string.Concat(
                    "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"",
                    layer.Digest,
                    "\",\"size\":",
                    layer.Size,
                    "}"))
                .ToArray();

            return string.Concat(
                "{\"schemaVersion\":2,\"layers\":[",
                string.Join(',', entries),
                "]}");
        }
    }
}
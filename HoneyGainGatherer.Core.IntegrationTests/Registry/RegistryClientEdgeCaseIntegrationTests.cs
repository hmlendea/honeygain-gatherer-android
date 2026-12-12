using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises additional registry-client edge cases over the real HTTP pipeline against a scripted handler.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientEdgeCaseIntegrationTests
    {
        private const string PlatformDigest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string ArmDigest = "sha256:arias0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";
        private const string Amd64Digest = "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private RegistryHttpHandler handler = null!;
        private System.Net.Http.HttpClient httpClient = null!;
        private RegistryClient client = null!;
        private GathererSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new RegistryHttpHandler();
            httpClient = new System.Net.Http.HttpClient(handler);
            client = new RegistryClient(httpClient);
            settings = new GathererSettings();
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenADefaultSettings_WhenResolving_ThenThePlatformManifestRequestCarriesTheDigestReference()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            Assert.That(handler.Requests[1].PathAndQuery, Does.EndWith(string.Concat("/manifests/", PlatformDigest)));
        }

        [Test]
        public async Task GivenAManifestList_WhenTheListContainsPlatformsWithoutMetadata_ThenTheyAreSkipped()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestListWithNullPlatform(PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenATokenResponseWithExtraFields_WhenRequestingAToken_ThenTheTokenIsExtracted()
        {
            handler.TokenPayload = "{ \"token\": \"anonymous-token\", \"expires_in\": 300, \"issued_at\": \"2026-12-12T00:00:00Z\" }";

            string token = await client.RequestAccessTokenAsync(settings, CancellationToken.None);

            Assert.That(token, Is.EqualTo("anonymous-token"));
        }

        [Test]
        public async Task GivenTheInvalidTag_WhenResolvingAndTheManifestIsMissing_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.AddManifest("latest", CreatePlatformManifest(("sha256:layer", 613)));
            settings.ImageTag = "6.13";
            handler.ManifestStatus = HttpStatusCode.NotFound;

            Assert.That(
                async () => await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());
        }

        [Test]
        public async Task GivenAManifestReferenceThatIsADigest_WhenResolving_ThenTheColonIsRetainedInTheAddress()
        {
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));
            settings.ImageTag = PlatformDigest;

            await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests[0].PathAndQuery, Does.EndWith(PlatformDigest));
                Assert.That(handler.Requests[0].PathAndQuery, Does.Not.Contain("%3A"));
            });
        }

        [Test]
        public async Task GivenMultipleBlobs_WhenOpeningOne_ThenOnlyTheRequestedBlobIsStreamed()
        {
            handler.AddBlob("sha256:first", [1, 1, 1]);
            handler.AddBlob("sha256:second", [2, 2, 2]);

            await using Stream stream = await client.OpenLayerAsync(settings, "token", "sha256:second", CancellationToken.None);

            using MemoryStream copy = new();
            await stream.CopyToAsync(copy);

            Assert.Multiple(() =>
            {
                Assert.That(copy.ToArray(), Is.EqualTo(new byte[] { 2, 2, 2 }));
                Assert.That(handler.Requests.Single().PathAndQuery, Does.EndWith("/blobs/sha256:second"));
            });
        }

        [Test]
        public async Task GivenAMissingBlob_WhenOpeningALayer_ThenAnHttpRequestExceptionIsThrown()
        {
            handler.AddBlob("sha256:present", [1]);

            Assert.That(
                async () => await client.OpenLayerAsync(settings, "token", "sha256:absent", CancellationToken.None),
                Throws.TypeOf<System.Net.Http.HttpRequestException>());
        }

        [Test]
        public async Task GivenTheDefaultSettings_WhenResolving_ThenTheTagRequestDoesNotCarryAuthorisation()
        {
            handler.AddManifest(settings.ImageTag, CreateManifestList("linux", "arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, CreatePlatformManifest(("sha256:layer", 613)));

            await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests[0].Authorization, Is.EqualTo("Bearer anonymous-token"));
                Assert.That(handler.Requests[1].Authorization, Is.EqualTo("Bearer anonymous-token"));
            });
        }

        [Test]
        public async Task GivenAMultiPlatformList_WhenResolvingForArm_ThenTheArmManifestIsChosen()
        {
            handler.AddManifest(settings.ImageTag, CreateMultiPlatformManifestList());
            handler.AddManifest(ArmDigest, CreatePlatformManifest(("sha256:arm", 613)));
            handler.AddManifest(Amd64Digest, CreatePlatformManifest(("sha256:amd", 873)));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(settings, "anonymous-token", "arm64", CancellationToken.None);

            Assert.That(manifest.Payload, Does.Contain("sha256:arm"));
        }

        [Test]
        public async Task GivenAMultiPlatformList_WhenResolvingForAmd64_ThenTheAmd64ManifestIsChosen()
        {
            handler.AddManifest(settings.ImageTag, CreateMultiPlatformManifestList());
            handler.AddManifest(ArmDigest, CreatePlatformManifest(("sha256:arm", 613)));
            handler.AddManifest(Amd64Digest, CreatePlatformManifest(("sha256:amd", 873)));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(settings, "anonymous-token", "amd64", CancellationToken.None);

            Assert.That(manifest.Payload, Does.Contain("sha256:amd"));
        }

        [Test]
        public async Task GivenALayerPayload_WhenParsing_ThenEveryLayerPreservesItsMediaTypeAndSize()
        {
            string payload = "{\"schemaVersion\":2,\"layers\":[" +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:a\",\"size\":613}," +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar\",\"digest\":\"sha256:b\",\"size\":873}]}";

            System.Collections.Generic.List<ImageLayer> layers = new(RegistryClient.ParseLayers(payload));

            Assert.Multiple(() =>
            {
                Assert.That(layers[0].Size, Is.EqualTo(613));
                Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(layers[0].MediaType), Is.True);
                Assert.That(layers[1].Size, Is.EqualTo(873));
                Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(layers[1].MediaType), Is.True);
            });
        }

        [Test]
        public void GivenAManifestPayloadWithoutLayers_WhenParsing_ThenAnInvalidOperationExceptionIsThrown()
            => Assert.That(
                () => RegistryClient.ParseLayers("{\"schemaVersion\":2}"),
                Throws.TypeOf<InvalidOperationException>());

        [Test]
        public void GivenABlankManifestPayload_WhenParsing_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => RegistryClient.ParseLayers("   "),
                Throws.ArgumentException);

        [Test]
        public async Task GivenATokenEndpoint_WhenRequestingAToken_ThenTheScopeTargetsTheConfiguredRepository()
        {
            settings.ImageRepository = "owner/repo";
            handler.TokenPayload = "{ \"token\": \"anonymous-token\" }";

            await client.RequestAccessTokenAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests.Single().PathAndQuery, Does.Contain("scope=repository:owner/repo:pull"));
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

        private static string CreateManifestListWithNullPlatform(string digest)
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{digest}}"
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
                      "digest": "{{ArmDigest}}",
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

            return string.Concat("{\"schemaVersion\":2,\"layers\":[", string.Join(',', entries), "]}");
        }
    }
}
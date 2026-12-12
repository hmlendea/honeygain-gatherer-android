using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies the boundaries and the failure paths of the registry client.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientRequestEdgeCaseTests
    {
        private const string PlatformDigest =
            "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private readonly GathererSettings settings = new();

        [Test]
        public async Task GivenABlob_WhenOpeningTheLayer_ThenTheStreamHoldsTheBlobBytes()
        {
            StubHttpMessageHandler handler = new();
            handler.AddBlob(PlatformDigest, [1, 2, 3, 4, 5]);

            RegistryClient client = new(new HttpClient(handler));

            using Stream stream = await client.OpenLayerAsync(
                settings,
                "anonymous-token",
                PlatformDigest,
                CancellationToken.None);

            using MemoryStream buffer = new();
            await stream.CopyToAsync(buffer, CancellationToken.None);

            Assert.That(buffer.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void GivenAnAbsentBlob_WhenOpeningTheLayer_ThenTheFailureStatusCodeSurfaces()
        {
            StubHttpMessageHandler handler = new();
            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.OpenLayerAsync(
                    settings,
                    "anonymous-token",
                    PlatformDigest,
                    CancellationToken.None),
                Throws.InstanceOf<HttpRequestException>());
        }

        [Test]
        public async Task GivenATagThatReturnsAPlatformManifest_WhenResolvingTheManifest_ThenTheTagIsUsedAsTheReference()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(
                settings.ImageTag,
                LayerArchiveFactory.CreatePlatformManifest(new LayerDescriptor("sha256:a", 10)));

            RegistryClient client = new(new HttpClient(handler));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Reference, Is.EqualTo(settings.ImageTag));
                Assert.That(manifest.Digest, Is.EqualTo(settings.ImageTag));
                Assert.That(manifest.IsPlatformSpecific, Is.False);
                Assert.That(manifest.Payload, Does.Contain("sha256:a"));
            });
        }

        [Test]
        public async Task GivenAManifestListWithMixedCasePlatforms_WhenResolvingTheManifest_ThenThePlatformIsMatched()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(settings.ImageTag, CreateManifestList("ARM64", "LINUX", PlatformDigest));
            handler.AddManifest(PlatformDigest, LayerArchiveFactory.CreatePlatformManifest(new LayerDescriptor("sha256:a", 10)));

            RegistryClient client = new(new HttpClient(handler));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
        }

        [Test]
        public async Task GivenAManifestListEntryWithoutADigest_WhenResolvingTheManifest_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(settings.ImageTag, CreateManifestList("arm64", "linux", string.Empty));

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.ResolveManifestAsync(
                    settings,
                    "anonymous-token",
                    "arm64",
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAManifestListEntryWithoutAPlatform_WhenResolvingTheManifest_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(
                settings.ImageTag,
                "{ \"schemaVersion\": 2, \"manifests\": [ { \"digest\": \"sha256:a\" } ] }");

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.ResolveManifestAsync(
                    settings,
                    "anonymous-token",
                    "arm64",
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAManifestListWithOnlyAnotherOperatingSystem_WhenResolvingTheManifest_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(settings.ImageTag, CreateManifestList("arm64", "windows", PlatformDigest));

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.ResolveManifestAsync(
                    settings,
                    "anonymous-token",
                    "arm64",
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAManifestThatExceedsTheSizeBound_WhenResolvingTheManifest_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(settings.ImageTag, new string('x', 4194305));

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.ResolveManifestAsync(
                    settings,
                    "anonymous-token",
                    "arm64",
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenANonStringToken_WhenRequestingTheAccessToken_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddToken("{ \"token\": 613 }");

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenANullToken_WhenRequestingTheAccessToken_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddToken("{ \"token\": null }");

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAMalformedTokenPayload_WhenRequestingTheAccessToken_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddToken("{ not json");

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenMissingRequestArguments_WhenCallingTheRegistryClient_ThenTheyAreValidated()
        {
            RegistryClient client = new(new HttpClient(new StubHttpMessageHandler()));

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => client.RequestAccessTokenAsync(null!, CancellationToken.None),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => client.ResolveManifestAsync(null!, "token", "arm64", CancellationToken.None),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => client.ResolveManifestAsync(settings, " ", "arm64", CancellationToken.None),
                    Throws.InstanceOf<ArgumentException>());
                Assert.That(
                    () => client.ResolveManifestAsync(settings, "token", " ", CancellationToken.None),
                    Throws.InstanceOf<ArgumentException>());
                Assert.That(
                    () => client.OpenLayerAsync(settings, "token", " ", CancellationToken.None),
                    Throws.InstanceOf<ArgumentException>());
            });
        }

        [Test]
        public void GivenMissingHttpClient_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new RegistryClient(null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenAWhitespaceManifestPayload_WhenParsingTheLayers_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => RegistryClient.ParseLayers("   "),
                Throws.InstanceOf<ArgumentException>());

        [Test]
        public void GivenAManifestWithoutALayerCollection_WhenParsingTheLayers_ThenAnInvalidOperationExceptionIsThrown()
            => Assert.That(
                () => RegistryClient.ParseLayers("{ \"schemaVersion\": 2 }"),
                Throws.TypeOf<InvalidOperationException>());

        private static string CreateManifestList(string architecture, string operatingSystem, string digest)
            => string.Concat(
                "{ \"schemaVersion\": 2, \"manifests\": [ { \"mediaType\": \"application/vnd.oci.image.manifest.v1+json\", \"digest\": \"",
                digest,
                "\", \"platform\": { \"architecture\": \"",
                architecture,
                "\", \"os\": \"",
                operatingSystem,
                "\" } } ] }");
    }
}

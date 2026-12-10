using System;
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
    /// Verifies the requests that the registry client makes and the platform that it selects.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientRequestTests
    {
        private const string PlatformDigest =
            "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private const string AmbiguousArchitectureDigest =
            "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private readonly GathererSettings settings = new();

        [Test]
        public async Task GivenATokenResponse_WhenRequestingTheAccessToken_ThenTheTokenIsReturned()
        {
            StubHttpMessageHandler handler = new();
            handler.AddToken(LayerArchiveFactory.CreateTokenPayload("anonymous-token"));

            RegistryClient client = new(new HttpClient(handler));

            string token = await client.RequestAccessTokenAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(token, Is.EqualTo("anonymous-token"));
                Assert.That(handler.RequestedAddresses, Has.Some.Contains("scope=repository:honeygain/honeygain:pull"));
            });
        }

        [Test]
        public async Task GivenAPayloadWithoutAToken_WhenRequestingTheAccessToken_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddToken("{ \"errors\": [] }");

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.RequestAccessTokenAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAManifestList_WhenResolvingTheManifest_ThenTheRequestedArchitectureIsSelected()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(
                settings.ImageTag,
                LayerArchiveFactory.CreateManifestList("arm64", PlatformDigest));
            handler.AddManifest(PlatformDigest, LayerArchiveFactory.CreatePlatformManifest(new LayerDescriptor("sha256:a", 10)));

            RegistryClient client = new(new HttpClient(handler));

            ResolvedImageManifest manifest = await client.ResolveManifestAsync(
                settings,
                "anonymous-token",
                "arm64",
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Digest, Is.EqualTo(PlatformDigest));
                Assert.That(manifest.IsPlatformSpecific, Is.True);
                Assert.That(manifest.Payload, Does.Contain("sha256:a"));
            });
        }

        [Test]
                public async Task GivenAnImageWithoutTheRequestedArchitecture_WhenResolvingTheManifest_ThenAnInvalidOperationExceptionIsThrown()
        {
            StubHttpMessageHandler handler = new();
            handler.AddManifest(
                settings.ImageTag,
                LayerArchiveFactory.CreateManifestList("amd64", AmbiguousArchitectureDigest));

            RegistryClient client = new(new HttpClient(handler));

            Assert.That(
                async () => await client.ResolveManifestAsync(
                    settings,
                    "anonymous-token",
                    "arm64",
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }
    }
}
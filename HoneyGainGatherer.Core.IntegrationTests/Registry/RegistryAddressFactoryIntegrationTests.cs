using System;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises the composed registry addresses through the real URI builder.
    /// </summary>
    [TestFixture]
    public sealed class RegistryAddressFactoryIntegrationTests
    {
        private GathererSettings settings = null!;

        [SetUp]
        public void SetUp() => settings = new GathererSettings();

        [Test]
        public void GivenSettings_WhenBuildingTheTokenAddress_ThenItTargetsTheAuthenticationHost()
        {
            Uri address = RegistryAddressFactory.CreateTokenAddress(settings);

            Assert.Multiple(() =>
            {
                Assert.That(address.Scheme, Is.EqualTo(Uri.UriSchemeHttps));
                Assert.That(address.Host, Is.EqualTo("auth.docker.io"));
                Assert.That(address.AbsolutePath, Is.EqualTo("/token"));
                Assert.That(address.Query, Does.Contain("service=registry.docker.io"));
                Assert.That(address.Query, Does.Contain("scope=repository:honeygain/honeygain:pull"));
            });
        }

        [Test]
        public void GivenAServiceNameWithSpecialCharacters_WhenBuildingTheTokenAddress_ThenTheQueryIsEscaped()
        {
            settings.RegistryServiceName = "registry service&name";

            Uri address = RegistryAddressFactory.CreateTokenAddress(settings);

            Assert.Multiple(() =>
            {
                Assert.That(address.Query, Does.Contain("registry%20service%26name"));
                Assert.That(address.Query, Does.Not.Contain("service&name&"));
            });
        }

        [Test]
        public void GivenSettings_WhenBuildingTheManifestAddress_ThenTheRepositoryAndTagArePlaced()
            => Assert.That(
                RegistryAddressFactory.CreateManifestAddress(settings, "latest").AbsoluteUri,
                Is.EqualTo("https://registry-1.docker.io/v2/honeygain/honeygain/manifests/latest"));

        [Test]
        public void GivenADigestReference_WhenBuildingTheManifestAddress_ThenTheColonIsRetained()
        {
            const string digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

            Uri address = RegistryAddressFactory.CreateManifestAddress(settings, digest);

            Assert.Multiple(() =>
            {
                Assert.That(address.AbsolutePath, Does.EndWith(digest));
                Assert.That(address.AbsoluteUri, Does.Not.Contain("%3A"));
            });
        }

        [Test]
        public void GivenARepositoryWithSeveralSegments_WhenBuildingTheBlobAddress_ThenEverySegmentIsRetained()
        {
            const string digest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";

            Uri address = RegistryAddressFactory.CreateBlobAddress(settings, digest);

            Assert.Multiple(() =>
            {
                Assert.That(address.AbsolutePath, Does.Contain("/v2/honeygain/honeygain/blobs/"));
                Assert.That(address.AbsolutePath, Does.EndWith(digest));
            });
        }

        [Test]
        public void GivenARepositoryWithASpecialSegment_WhenBuildingTheBlobAddress_ThenTheSegmentIsEscaped()
        {
            settings.ImageRepository = "owner repo/image";

            Uri address = RegistryAddressFactory.CreateBlobAddress(settings, "sha256:abc");

            Assert.Multiple(() =>
            {
                Assert.That(address.AbsolutePath, Does.Contain("owner%20repo"));
                Assert.That(address.AbsolutePath, Does.Contain("/image/"));
            });
        }

        [Test]
        public void GivenTheAcceptHeader_WhenInspected_ThenItRequestsEveryManifestShape()
        {
            string header = RegistryAddressFactory.TagManifestAcceptHeader;

            Assert.Multiple(() =>
            {
                Assert.That(header, Does.Contain("application/vnd.oci.image.index.v1+json"));
                Assert.That(header, Does.Contain("application/vnd.docker.distribution.manifest.list.v2+json"));
                Assert.That(header, Does.Contain("application/vnd.oci.image.manifest.v1+json"));
                Assert.That(header, Does.Contain("application/vnd.docker.distribution.manifest.v2+json"));
            });
        }

        [Test]
        public void GivenCustomSettings_WhenBuildingEveryAddress_ThenTheConfiguredHostsAreUsed()
        {
            settings.RegistryHost = "test.url.ro";
            settings.RegistryAuthenticationHost = "test.url.md";

            Assert.Multiple(() =>
            {
                Assert.That(RegistryAddressFactory.CreateTokenAddress(settings).Host, Is.EqualTo("test.url.md"));
                Assert.That(RegistryAddressFactory.CreateManifestAddress(settings, "latest").Host, Is.EqualTo("test.url.ro"));
                Assert.That(RegistryAddressFactory.CreateBlobAddress(settings, "sha256:abc").Host, Is.EqualTo("test.url.ro"));
            });
        }

        [Test]
        public void GivenAbsentSettings_WhenBuildingAnAddress_ThenAnArgumentNullExceptionIsThrown()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => RegistryAddressFactory.CreateTokenAddress(null!), Throws.ArgumentNullException);
                Assert.That(() => RegistryAddressFactory.CreateManifestAddress(null!, "latest"), Throws.ArgumentNullException);
                Assert.That(() => RegistryAddressFactory.CreateBlobAddress(null!, "sha256:abc"), Throws.ArgumentNullException);
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyReference_WhenBuildingTheManifestAddress_ThenAnArgumentExceptionIsThrown(string reference)
            => Assert.That(
                () => RegistryAddressFactory.CreateManifestAddress(settings, reference),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyDigest_WhenBuildingTheBlobAddress_ThenAnArgumentExceptionIsThrown(string digest)
            => Assert.That(
                () => RegistryAddressFactory.CreateBlobAddress(settings, digest),
                Throws.ArgumentException);
    }
}
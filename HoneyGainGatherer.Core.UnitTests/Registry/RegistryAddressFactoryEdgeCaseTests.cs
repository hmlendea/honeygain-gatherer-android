using System;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies validation and escaping at registry address boundaries.
    /// </summary>
    [TestFixture]
    public sealed class RegistryAddressFactoryEdgeCaseTests
    {
        [Test]
        public void GivenARepositoryWithNestedAndEncodedSegments_WhenCreatingAManifestAddress_ThenEachSegmentIsEscaped()
        {
            GathererSettings settings = new()
            {
                ImageRepository = "team name/honeygain"
            };

            Uri address = RegistryAddressFactory.CreateManifestAddress(settings, "release candidate");

            Assert.That(
                address.AbsoluteUri,
                Is.EqualTo("https://registry-1.docker.io/v2/team%20name/honeygain/manifests/release%20candidate"));
        }

        [Test]
        public void GivenARepositoryWithEmptySegments_WhenCreatingABlobAddress_ThenEmptySegmentsAreRemoved()
        {
            GathererSettings settings = new()
            {
                ImageRepository = "/team//honeygain/"
            };

            Uri address = RegistryAddressFactory.CreateBlobAddress(settings, "sha256:abc");

            Assert.That(address.AbsolutePath, Is.EqualTo("/v2/team/honeygain/blobs/sha256:abc"));
        }

        [Test]
        public void GivenAServiceNameWithSpaces_WhenCreatingATokenAddress_ThenTheServiceIsEscaped()
        {
            GathererSettings settings = new()
            {
                RegistryServiceName = "registry service"
            };

            Uri address = RegistryAddressFactory.CreateTokenAddress(settings);

            Assert.That(address.Query, Does.Contain("service=registry%20service"));
        }

        [Test]
        public void GivenMissingReference_WhenCreatingAManifestAddress_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => RegistryAddressFactory.CreateManifestAddress(new GathererSettings(), " "),
                Throws.InstanceOf<ArgumentException>());

        [Test]
        public void GivenMissingDigest_WhenCreatingABlobAddress_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => RegistryAddressFactory.CreateBlobAddress(new GathererSettings(), null!),
                Throws.InstanceOf<ArgumentException>());

        [Test]
        public void GivenMissingSettings_WhenCreatingAManifestAddress_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => RegistryAddressFactory.CreateManifestAddress(null!, "latest"),
                Throws.ArgumentNullException);

        [Test]
        public void GivenMissingSettings_WhenCreatingABlobAddress_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => RegistryAddressFactory.CreateBlobAddress(null!, "sha256:abc"),
                Throws.ArgumentNullException);

        [Test]
        public void GivenTheTagManifestAcceptHeader_WhenInspecting_ThenEverySupportedManifestTypeIsPresent()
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
    }
}

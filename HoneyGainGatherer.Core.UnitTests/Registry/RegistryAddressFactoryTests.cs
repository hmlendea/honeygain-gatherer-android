using System;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies the registry addresses that the settings describe.
    /// </summary>
    [TestFixture]
    public sealed class RegistryAddressFactoryTests
    {
        private readonly GathererSettings settings = new();

        [Test]
        public void GivenSettings_WhenCreatingTheTokenAddress_ThenTheAuthenticationHostAndPullScopeAreUsed()
        {
            Uri address = RegistryAddressFactory.CreateTokenAddress(settings);

            Assert.Multiple(() =>
            {
                Assert.That(address.Host, Is.EqualTo("auth.docker.io"));
                Assert.That(address.AbsolutePath, Is.EqualTo("/token"));
                Assert.That(address.Query, Does.Contain("service=registry.docker.io"));
                Assert.That(address.Query, Does.Contain("scope=repository:honeygain/honeygain:pull"));
            });
        }

        [Test]
        public void GivenSettings_WhenCreatingAManifestAddress_ThenTheRepositoryAndReferenceAreEncoded()
        {
            Uri address = RegistryAddressFactory.CreateManifestAddress(settings, "latest");

            Assert.That(
                address.AbsoluteUri,
                Is.EqualTo("https://registry-1.docker.io/v2/honeygain/honeygain/manifests/latest"));
        }

        [Test]
        public void GivenADigestReference_WhenCreatingAManifestAddress_ThenTheDigestIsRetained()
        {
            const string digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

            Uri address = RegistryAddressFactory.CreateManifestAddress(settings, digest);

            Assert.That(address.AbsolutePath, Does.EndWith(digest));
        }

        [Test]
        public void GivenADigest_WhenCreatingABlobAddress_ThenTheDigestIsEncoded()
        {
            const string digest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";

            Uri address = RegistryAddressFactory.CreateBlobAddress(settings, digest);

            Assert.That(
                address.AbsoluteUri,
                Is.EqualTo(string.Concat(
                    "https://registry-1.docker.io/v2/honeygain/honeygain/blobs/",
                    digest)));
        }

        [Test]
        public void GivenAbsentSettings_WhenCreatingTheTokenAddress_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => RegistryAddressFactory.CreateTokenAddress(null!),
                Throws.ArgumentNullException);
    }
}
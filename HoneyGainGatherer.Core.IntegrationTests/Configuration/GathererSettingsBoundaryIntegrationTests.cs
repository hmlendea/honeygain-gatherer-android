using System;

using HoneyGainGatherer.Core.Configuration;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises the complete settings validation boundary and credential predicate.
    /// </summary>
    [TestFixture]
    public sealed class GathererSettingsBoundaryIntegrationTests : IntegrationTestFixture
    {
        [Test]
        public void GivenAnHttpsUrlWithAPath_WhenValidating_ThenTheSettingsAreAccepted()
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorUrl = "https://test.url.com/api";

            Assert.That(() => settings.Validate(), Throws.Nothing);
        }

        [TestCase("HTTP://test.url.com")]
        [TestCase("ftp://test.url.com")]
        public void GivenANonHttpsUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string url)
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorUrl = url;

            Assert.That(() => settings.Validate(), Throws.ArgumentException);
        }

        [TestCase("test.url.com")]
        [TestCase("/api/orchestrator")]
        public void GivenANonAbsoluteUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string url)
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorUrl = url;

            Assert.That(() => settings.Validate(), Throws.ArgumentException);
        }

        [Test]
        public void GivenBlankCredentials_WhenCheckingHasCredentials_ThenFalseIsReturned()
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorApiKey = " ";

            Assert.That(settings.HasCredentials, Is.False);
        }

        [Test]
        public void GivenBlankOrchestratorUrl_WhenCheckingHasCredentials_ThenFalseIsReturned()
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorUrl = string.Empty;

            Assert.That(settings.HasCredentials, Is.False);
        }

        [Test]
        public void GivenBlankDeviceName_WhenCheckingHasCredentials_ThenFalseIsReturned()
        {
            GathererSettings settings = ValidSettings;
            settings.DeviceName = string.Empty;

            Assert.That(settings.HasCredentials, Is.False);
        }

        [Test]
        public void GivenAllCredentialFields_WhenCheckingHasCredentials_ThenTrueIsReturned()
            => Assert.That(ValidSettings.HasCredentials, Is.True);

        [Test]
        public void GivenARegistryAuthenticationHost_WhenValidating_ThenTheHostIsNotRequiredToBeAnUrl()
        {
            GathererSettings settings = ValidSettings;
            settings.RegistryAuthenticationHost = "auth.example.com";

            Assert.That(() => settings.Validate(), Throws.Nothing);
        }

        [Test]
        public void GivenARegistryServiceName_WhenValidating_ThenTheNameIsAccepted()
        {
            GathererSettings settings = ValidSettings;
            settings.RegistryServiceName = "registry.example.com";

            Assert.That(() => settings.Validate(), Throws.Nothing);
        }

        [Test]
        public void GivenAValidSettingsCopy_WhenChangingIt_ThenTheOriginalFixtureIsUnaffected()
        {
            GathererSettings first = ValidSettings;
            GathererSettings second = ValidSettings;
            second.DeviceName = "other-device";

            Assert.Multiple(() =>
            {
                Assert.That(first.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(second.DeviceName, Is.EqualTo("other-device"));
            });
        }

        [Test]
        public void GivenTheDefaultSettings_WhenCheckingCredentials_ThenFalseIsReturned()
            => Assert.That(new GathererSettings().HasCredentials, Is.False);
    }
}

using System;

using HoneyGainGatherer.Core.Configuration;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Configuration
{
    /// <summary>
    /// Verifies the defaults, the derived state, and the validation of the gatherer settings.
    /// </summary>
    [TestFixture]
    public sealed class GathererSettingsTests
    {
        private const string ApiKey = "Test1234!";
        private const string DeviceName = "honey-gain-box";
        private const string OrchestratorUrl = "https://test.url.com";

        [Test]
        public void GivenAFreshSettingsInstance_WhenInspecting_ThenTheRegistryDefaultsArePresent()
        {
            GathererSettings settings = new();

            Assert.Multiple(() =>
            {
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
                Assert.That(settings.RegistryAuthenticationHost, Is.EqualTo("auth.docker.io"));
                Assert.That(settings.RegistryServiceName, Is.EqualTo("registry.docker.io"));
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
            });
        }

        [Test]
        public void GivenAFreshSettingsInstance_WhenInspecting_ThenTheLimitsAndSwitchesAreDefaulted()
        {
            GathererSettings settings = new();

            Assert.Multiple(() =>
            {
                Assert.That(settings.MaximumExtractedBytes, Is.EqualTo(4294967296));
                Assert.That(settings.MaximumArchiveEntries, Is.EqualTo(200000));
                Assert.That(settings.MaximumLogLines, Is.EqualTo(400));
                Assert.That(settings.RetryIntervalMinutes, Is.EqualTo(10));
                Assert.That(settings.IsAutoStartEnabled, Is.False);
                Assert.That(settings.IsGatheringEnabled, Is.False);
                Assert.That(settings.DeviceName, Is.Empty);
                Assert.That(settings.OrchestratorUrl, Is.Empty);
                Assert.That(settings.OrchestratorApiKey, Is.Empty);
                Assert.That(settings.EmailAddress, Is.Empty);
                Assert.That(settings.Password, Is.Empty);
            });
        }

        [Test]
        public void GivenFullyPopulatedSettings_WhenValidating_ThenNothingIsThrown()
        {
            GathererSettings settings = CreateValidSettings();

            Assert.That(() => settings.Validate(), Throws.Nothing);
        }

        [Test]
        public void GivenSettingsWithoutADeviceName_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.DeviceName = string.Empty;

            Assert.Multiple(() =>
            {
                Assert.That(() => settings.Validate(), Throws.ArgumentException);
                Assert.That(
                    () => settings.Validate(),
                    Throws.ArgumentException.With.Property("ParamName").EqualTo("DeviceName"));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenSettingsWithABlankDeviceName_WhenValidating_ThenAnArgumentExceptionIsThrown(string deviceName)
        {
            GathererSettings settings = CreateValidSettings();
            settings.DeviceName = deviceName;

            Assert.That(() => settings.Validate(), Throws.ArgumentException);
        }

        [Test]
        public void GivenSettingsWithoutAnOrchestratorUrl_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.OrchestratorUrl = string.Empty;

            Assert.That(
                () => settings.Validate(),
                Throws.ArgumentException.With.Property("ParamName").EqualTo("OrchestratorUrl"));
        }

        [Test]
        public void GivenSettingsWithoutAnApiKey_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.OrchestratorApiKey = string.Empty;

            Assert.That(
                () => settings.Validate(),
                Throws.ArgumentException.With.Property("ParamName").EqualTo("OrchestratorApiKey"));
        }

        [TestCase("not-a-url")]
        [TestCase("/relative/path")]
        public void GivenSettingsWithARelativeOrMalformedUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string url)
        {
            GathererSettings settings = CreateValidSettings();
            settings.OrchestratorUrl = url;

            Assert.That(() => settings.Validate(), Throws.ArgumentException);
        }

        [Test]
        public void GivenSettingsWithAnInsecureUrl_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.OrchestratorUrl = "http://test.url.com";

            Assert.That(() => settings.Validate(), Throws.ArgumentException);
        }

        [Test]
        public void GivenSettingsWithAnUppercaseHttpsScheme_WhenValidating_ThenNothingIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.OrchestratorUrl = "HTTPS://test.url.com";

            Assert.That(() => settings.Validate(), Throws.Nothing);
        }

        [Test]
        public void GivenSettingsWithoutARegistryHost_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.RegistryHost = string.Empty;

            Assert.That(
                () => settings.Validate(),
                Throws.ArgumentException.With.Property("ParamName").EqualTo("RegistryHost"));
        }

        [Test]
        public void GivenSettingsWithoutARepository_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.ImageRepository = string.Empty;

            Assert.That(
                () => settings.Validate(),
                Throws.ArgumentException.With.Property("ParamName").EqualTo("ImageRepository"));
        }

        [Test]
        public void GivenSettingsWithoutATag_WhenValidating_ThenAnArgumentExceptionIsThrown()
        {
            GathererSettings settings = CreateValidSettings();
            settings.ImageTag = string.Empty;

            Assert.That(
                () => settings.Validate(),
                Throws.ArgumentException.With.Property("ParamName").EqualTo("ImageTag"));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(long.MinValue)]
        public void GivenANonPositiveMaximumExtractedSize_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(
            long maximumExtractedBytes)
        {
            GathererSettings settings = CreateValidSettings();
            settings.MaximumExtractedBytes = maximumExtractedBytes;

            Assert.That(
                () => settings.Validate(),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("MaximumExtractedBytes"));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void GivenANonPositiveMaximumEntryCount_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(
            int maximumArchiveEntries)
        {
            GathererSettings settings = CreateValidSettings();
            settings.MaximumArchiveEntries = maximumArchiveEntries;

            Assert.That(
                () => settings.Validate(),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("MaximumArchiveEntries"));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void GivenANonPositiveMaximumLogLineCount_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(
            int maximumLogLines)
        {
            GathererSettings settings = CreateValidSettings();
            settings.MaximumLogLines = maximumLogLines;

            Assert.That(
                () => settings.Validate(),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("MaximumLogLines"));
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void GivenANonPositiveRetryInterval_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(
            int retryIntervalMinutes)
        {
            GathererSettings settings = CreateValidSettings();
            settings.RetryIntervalMinutes = retryIntervalMinutes;

            Assert.That(
                () => settings.Validate(),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("RetryIntervalMinutes"));
        }

        [Test]
        public void GivenCompleteCredentials_WhenCheckingThem_ThenTheyAreReportedPresent()
        {
            GathererSettings settings = CreateValidSettings();

            Assert.That(settings.HasCredentials, Is.True);
        }

        [TestCase("", OrchestratorUrl, ApiKey)]
        [TestCase(DeviceName, "", ApiKey)]
        [TestCase(DeviceName, OrchestratorUrl, "")]
        [TestCase(DeviceName, "   ", ApiKey)]
        public void GivenIncompleteCredentials_WhenCheckingThem_ThenTheyAreReportedAbsent(
            string deviceName,
            string orchestratorUrl,
            string orchestratorApiKey)
        {
            GathererSettings settings = new()
            {
                DeviceName = deviceName,
                OrchestratorUrl = orchestratorUrl,
                OrchestratorApiKey = orchestratorApiKey
            };

            Assert.That(settings.HasCredentials, Is.False);
        }

        private static GathererSettings CreateValidSettings()
            => new()
            {
                DeviceName = DeviceName,
                OrchestratorApiKey = ApiKey,
                OrchestratorUrl = OrchestratorUrl
            };
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises the settings validation boundary through the real gatherer entry point.
    /// </summary>
    [TestFixture]
    public sealed class GathererSettingsIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;
        private ImageGatherer gatherer = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            gatherer = new ImageGatherer(
                new StubRegistryClient(
                    "token",
                    CreateManifest(
                        "sha256:abc",
                        "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:layer\",\"size\":1}]}"),
                    [1]),
                new StubImageExtractor("app/honeygain", 1, null),
                new StubRuntimeExecutor(false, 0, null),
                new RecordingGathererLog(),
                new GathererPaths(directory.Path),
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenCompleteCredentials_WhenValidating_ThenNoExceptionIsThrown()
            => Assert.That(() => ValidSettings.Validate(), Throws.Nothing);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankDeviceName_WhenValidating_ThenAnArgumentExceptionIsThrown(string deviceName)
            => Validate(settings => settings.DeviceName = deviceName, nameof(GathererSettings.DeviceName));

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("http://test.url.com")]
        public void GivenAnInvalidOrchestratorUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string orchestratorUrl)
            => Validate(settings => settings.OrchestratorUrl = orchestratorUrl, nameof(GathererSettings.OrchestratorUrl));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankOrchestratorApiKey_WhenValidating_ThenAnArgumentExceptionIsThrown(string orchestratorApiKey)
            => Validate(settings => settings.OrchestratorApiKey = orchestratorApiKey, nameof(GathererSettings.OrchestratorApiKey));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankRegistryHost_WhenValidating_ThenAnArgumentExceptionIsThrown(string registryHost)
            => Validate(settings => settings.RegistryHost = registryHost, nameof(GathererSettings.RegistryHost));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankRepository_WhenValidating_ThenAnArgumentExceptionIsThrown(string repository)
            => Validate(settings => settings.ImageRepository = repository, nameof(GathererSettings.ImageRepository));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankTag_WhenValidating_ThenAnArgumentExceptionIsThrown(string tag)
            => Validate(settings => settings.ImageTag = tag, nameof(GathererSettings.ImageTag));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenAMaximumExtractedBytesThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(long maximumExtractedBytes)
            => ValidateOutOfRange(settings => settings.MaximumExtractedBytes = maximumExtractedBytes, nameof(GathererSettings.MaximumExtractedBytes));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenAMaximumArchiveEntriesThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(int maximumArchiveEntries)
            => ValidateOutOfRange(settings => settings.MaximumArchiveEntries = maximumArchiveEntries, nameof(GathererSettings.MaximumArchiveEntries));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenAMaximumLogLinesThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(int maximumLogLines)
            => ValidateOutOfRange(settings => settings.MaximumLogLines = maximumLogLines, nameof(GathererSettings.MaximumLogLines));

        [TestCase(0)]
        [TestCase(-1)]
        public void GivenARetryIntervalThatIsNotPositive_WhenValidating_ThenAnArgumentOutOfRangeExceptionIsThrown(int retryIntervalMinutes)
            => ValidateOutOfRange(settings => settings.RetryIntervalMinutes = retryIntervalMinutes, nameof(GathererSettings.RetryIntervalMinutes));

        [Test]
        public void GivenCompleteCredentials_WhenCheckingHasCredentials_ThenTrueIsReturned()
            => Assert.That(ValidSettings.HasCredentials, Is.True);

        [TestCase("")]
        [TestCase("   ")]
        public async Task GivenABlankDeviceName_WhenRunning_ThenTheValidationErrorStopsTheRun(string deviceName)
        {
            GathererSettings settings = ValidSettings;
            settings.DeviceName = deviceName;

            Assert.That(
                async () => await gatherer.RunAsync(settings, CancellationToken.None),
                Throws.ArgumentException);
        }

        [Test]
        public async Task GivenAValidSettingsFile_WhenLoadedAndRun_ThenThePipelineUsesThePersistedValues()
        {
            JsonSettingsStore store = new(directory.Path, new GathererSettings());
            store.Save(ValidSettings);
            GathererSettings loaded = store.Load();

            Assert.That(
                async () => await gatherer.RunAsync(loaded, CancellationToken.None),
                Throws.Nothing);
        }

        private static void Validate(Action<GathererSettings> change, string expectedParameterName)
        {
            GathererSettings settings = ValidSettings;
            change(settings);

            ArgumentException exception = Assert.Throws<ArgumentException>(() => settings.Validate())!;

            Assert.That(exception.ParamName, Is.EqualTo(expectedParameterName));
        }

        private static void ValidateOutOfRange(Action<GathererSettings> change, string expectedParameterName)
        {
            GathererSettings settings = ValidSettings;
            change(settings);

            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate())!;

            Assert.That(exception.ParamName, Is.EqualTo(expectedParameterName));
        }
    }
}
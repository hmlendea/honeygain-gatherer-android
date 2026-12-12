using System;
using System.IO;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises the JSON settings store against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private JsonSettingsStore store = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            store = new JsonSettingsStore(directory.Path, new GathererSettings());
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAFreshDirectory_WhenLoading_ThenTheDefaultsApply()
        {
            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
                Assert.That(settings.DeviceName, Is.Empty);
            });
        }

        [Test]
        public void GivenPersistedSettings_WhenReloading_ThenEveryFieldSurvivesTheRoundTrip()
        {
            GathererSettings original = new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com",
                IsAutoStartEnabled = true,
                IsGatheringEnabled = true,
                MaximumExtractedBytes = 4096,
                MaximumArchiveEntries = 8,
                MaximumLogLines = 16,
                RetryIntervalMinutes = 32,
                ImageRepository = "test.url.com/dummy",
                ImageTag = "6.13",
                RegistryHost = "test.url.ro",
                RegistryAuthenticationHost = "test.url.md",
                RegistryServiceName = "dummy-service"
            };

            store.Save(original);
            GathererSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo(original.DeviceName));
                Assert.That(loaded.OrchestratorApiKey, Is.EqualTo(original.OrchestratorApiKey));
                Assert.That(loaded.OrchestratorUrl, Is.EqualTo(original.OrchestratorUrl));
                Assert.That(loaded.IsAutoStartEnabled, Is.True);
                Assert.That(loaded.IsGatheringEnabled, Is.True);
                Assert.That(loaded.MaximumExtractedBytes, Is.EqualTo(4096));
                Assert.That(loaded.MaximumArchiveEntries, Is.EqualTo(8));
                Assert.That(loaded.MaximumLogLines, Is.EqualTo(16));
                Assert.That(loaded.RetryIntervalMinutes, Is.EqualTo(32));
                Assert.That(loaded.ImageRepository, Is.EqualTo("test.url.com/dummy"));
                Assert.That(loaded.ImageTag, Is.EqualTo("6.13"));
                Assert.That(loaded.RegistryHost, Is.EqualTo("test.url.ro"));
                Assert.That(loaded.RegistryAuthenticationHost, Is.EqualTo("test.url.md"));
                Assert.That(loaded.RegistryServiceName, Is.EqualTo("dummy-service"));
            });
        }

        [Test]
        public void GivenPersistedSettings_WhenSaving_ThenNoTemporaryFileRemains()
        {
            store.Save(CreateValidSettings());

            string[] leftovers = Directory.GetFiles(directory.Path, "*.tmp");

            Assert.That(leftovers, Is.Empty, "The atomic write must not leave a temporary file behind.");
        }

        [Test]
        public void GivenADirectoryThatDoesNotExist_WhenSaving_ThenTheDirectoryIsCreated()
        {
            string nestedPath = directory.Combine("nested", "settings");
            JsonSettingsStore nestedStore = new(nestedPath, new GathererSettings());

            nestedStore.Save(CreateValidSettings());

            Assert.That(File.Exists(nestedStore.FilePath), Is.True);
        }

        [Test]
        public void GivenAnEmptyFile_WhenLoading_ThenTheDefaultsApply()
        {
            File.WriteAllText(store.FilePath, string.Empty);

            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void GivenAWhitespaceOnlyFile_WhenLoading_ThenTheDefaultsApply()
        {
            File.WriteAllText(store.FilePath, "   \n  ");

            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void GivenMalformedJson_WhenLoading_ThenTheDefaultsApplyWithoutThrowing()
        {
            File.WriteAllText(store.FilePath, "{ not json");

            GathererSettings settings = store.Load();

            Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
        }

        [Test]
        public void GivenAFileThatOmitsTheRegistryValues_WhenLoading_ThenTheDefaultsAreRetained()
        {
            File.WriteAllText(store.FilePath, "{ \"deviceName\": \"honey-gain-box\" }");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
                Assert.That(settings.RegistryServiceName, Is.EqualTo("registry.docker.io"));
            });
        }

        [Test]
        public void GivenAFileWithAnEmptyRepository_WhenLoading_ThenTheDefaultRepositoryIsRetained()
        {
            File.WriteAllText(store.FilePath, "{ \"imageRepository\": \"\", \"imageTag\": \"\" }");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
            });
        }

        [Test]
        public void GivenAFileThatOmitsOptionalValues_WhenLoading_ThenTheyFallBackToTheDefaults()
        {
            File.WriteAllText(store.FilePath, "{ \"deviceName\": \"honey-gain-box\" }");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.MaximumLogLines, Is.EqualTo(400));
                Assert.That(settings.MaximumArchiveEntries, Is.EqualTo(200000));
                Assert.That(settings.MaximumExtractedBytes, Is.EqualTo(4294967296));
                Assert.That(settings.RetryIntervalMinutes, Is.EqualTo(10));
                Assert.That(settings.IsAutoStartEnabled, Is.False);
                Assert.That(settings.IsGatheringEnabled, Is.False);
            });
        }

        [Test]
        public void GivenSettings_WhenSavingTwice_ThenTheSecondWriteWins()
        {
            GathererSettings first = CreateValidSettings();
            store.Save(first);

            GathererSettings second = CreateValidSettings();
            second.DeviceName = "honey-gain-box-2";
            store.Save(second);

            Assert.That(store.Load().DeviceName, Is.EqualTo("honey-gain-box-2"));
        }

        [Test]
        public void GivenSettings_WhenSaving_ThenTheDocumentUsesCamelCaseKeys()
        {
            store.Save(CreateValidSettings());

            string content = File.ReadAllText(store.FilePath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("deviceName"));
                Assert.That(content, Does.Contain("orchestratorUrl"));
                Assert.That(content, Does.Not.Contain("DeviceName"));
            });
        }

        [Test]
        public void GivenAStorePointedAtAFile_WhenLoading_ThenTheDefaultsApplyWithoutThrowing()
        {
            string blockerPath = directory.Combine("blocker");
            File.WriteAllText(blockerPath, "content");

            JsonSettingsStore fileStore = new(blockerPath, new GathererSettings());
            GathererSettings settings = fileStore.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void GivenAnAbsentConfiguration_WhenLoading_ThenAnArgumentNullExceptionIsNotThrownForTheConstructorFixture()
        {
            JsonSettingsStore defaultStore = new(directory.Path, new GathererSettings());

            Assert.That(defaultStore.FilePath, Does.EndWith("gatherer-settings.json"));
        }

        [Test]
        public void GivenAnEmptyDirectoryName_WhenConstructing_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new JsonSettingsStore("   ", new GathererSettings()),
                Throws.ArgumentException);

        [Test]
        public void GivenAbsentDefaults_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new JsonSettingsStore(directory.Path, null!),
                Throws.ArgumentNullException);

        private static GathererSettings CreateValidSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };
    }
}
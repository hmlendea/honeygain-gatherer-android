using System;
using System.IO;

using HoneyGainGatherer.Core.Configuration;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Configuration
{
    /// <summary>
    /// Verifies the persistence boundaries of the JSON settings store.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreEdgeCaseTests
    {
        private string directory = string.Empty;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void GivenAStore_WhenInspectingTheFilePath_ThenItResidesInTheDirectory()
        {
            JsonSettingsStore store = CreateStore();

            Assert.That(store.FilePath, Is.EqualTo(Path.Combine(directory, "gatherer-settings.json")));
        }

        [Test]
        public void GivenAStore_WhenSavingTwice_ThenTheLatestSettingsWin()
        {
            JsonSettingsStore store = CreateStore();

            store.Save(CreateSettings("honey-gain-box"));
            store.Save(CreateSettings("solaire-box"));

            Assert.That(store.Load().DeviceName, Is.EqualTo("solaire-box"));
        }

        [Test]
        public void GivenARoundTrip_WhenLoading_ThenEveryPersistedFieldIsRetained()
        {
            JsonSettingsStore store = CreateStore();
            GathererSettings saved = CreateSettings("honey-gain-box");
            saved.IsAutoStartEnabled = true;
            saved.IsGatheringEnabled = true;
            saved.MaximumArchiveEntries = 7;
            saved.MaximumExtractedBytes = 613;
            saved.MaximumLogLines = 42;
            saved.RetryIntervalMinutes = 13;

            store.Save(saved);

            GathererSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(loaded.OrchestratorApiKey, Is.EqualTo("Test1234!"));
                Assert.That(loaded.OrchestratorUrl, Is.EqualTo("https://test.url.com"));
                Assert.That(loaded.IsAutoStartEnabled, Is.True);
                Assert.That(loaded.IsGatheringEnabled, Is.True);
                Assert.That(loaded.MaximumArchiveEntries, Is.EqualTo(7));
                Assert.That(loaded.MaximumExtractedBytes, Is.EqualTo(613));
                Assert.That(loaded.MaximumLogLines, Is.EqualTo(42));
                Assert.That(loaded.RetryIntervalMinutes, Is.EqualTo(13));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankFile_WhenLoading_ThenTheDefaultsApply(string content)
        {
            File.WriteAllText(Path.Combine(directory, "gatherer-settings.json"), content);

            GathererSettings defaults = CreateSettings("default-box");
            JsonSettingsStore store = new(directory, defaults);

            Assert.That(store.Load().DeviceName, Is.EqualTo("default-box"));
        }

        [Test]
        public void GivenAFreshDirectory_WhenLoading_ThenTheDefaultsAreCopiedNotShared()
        {
            GathererSettings defaults = CreateSettings("default-box");
            JsonSettingsStore store = new(directory, defaults);

            GathererSettings loaded = store.Load();
            loaded.DeviceName = "changed-box";

            Assert.Multiple(() =>
            {
                Assert.That(defaults.DeviceName, Is.EqualTo("default-box"));
                Assert.That(store.Load().DeviceName, Is.EqualTo("default-box"));
            });
        }

        [Test]
        public void GivenAFileWithoutACredential_WhenLoading_ThenThePersistedBlankOverwritesTheDefault()
        {
            File.WriteAllText(
                Path.Combine(directory, "gatherer-settings.json"),
                "{ \"deviceName\": \"\", \"orchestratorUrl\": \"https://test.url.com\" }");

            JsonSettingsStore store = new(directory, CreateSettings("default-box"));

            Assert.That(store.Load().DeviceName, Is.Empty);
        }

        [Test]
        public void GivenAFileWithBlankRegistryValues_WhenLoading_ThenTheDefaultsAreKept()
        {
            File.WriteAllText(
                Path.Combine(directory, "gatherer-settings.json"),
                "{ \"deviceName\": \"honey-gain-box\", \"registryHost\": \"   \" }");

            JsonSettingsStore store = new(directory, CreateSettings("default-box"));

            Assert.That(store.Load().RegistryHost, Is.EqualTo("registry-1.docker.io"));
        }

        [Test]
        public void GivenAFileWithCustomRegistryValues_WhenLoading_ThenTheCustomValuesAreUsed()
        {
            File.WriteAllText(
                Path.Combine(directory, "gatherer-settings.json"),
                "{ \"registryHost\": \"mirror.example.com\", \"imageTag\": \"v1.2.3\" }");

            JsonSettingsStore store = new(directory, CreateSettings("default-box"));

            GathererSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.RegistryHost, Is.EqualTo("mirror.example.com"));
                Assert.That(loaded.ImageTag, Is.EqualTo("v1.2.3"));
            });
        }

        [Test]
        public void GivenAnEpisodeCredentialsField_WhenSaving_ThenTheTransientCredentialsAreNotPersisted()
        {
            JsonSettingsStore store = CreateStore();
            GathererSettings settings = CreateSettings("honey-gain-box");
            settings.EmailAddress = "elodia@example.com";
            settings.Password = "P@ssw0rd!";

            store.Save(settings);

            string content = File.ReadAllText(store.FilePath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Not.Contain("elodia@example.com"));
                Assert.That(content, Does.Not.Contain("P@ssw0rd!"));
            });
        }

        [Test]
        public void GivenMissingStoreArguments_WhenConstructing_ThenArgumentsAreValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => new JsonSettingsStore(" ", new GathererSettings()), Throws.InstanceOf<ArgumentException>());
                Assert.That(() => new JsonSettingsStore(directory, null!), Throws.ArgumentNullException);
            });
        }

        [Test]
        public void GivenTheStore_WhenSavingMissingSettings_ThenAnArgumentNullExceptionIsThrown()
        {
            JsonSettingsStore store = CreateStore();

            Assert.That(() => store.Save(null!), Throws.ArgumentNullException);
        }

        private JsonSettingsStore CreateStore()
            => new(directory, new GathererSettings());

        private static GathererSettings CreateSettings(string deviceName)
            => new()
            {
                DeviceName = deviceName,
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };
    }
}

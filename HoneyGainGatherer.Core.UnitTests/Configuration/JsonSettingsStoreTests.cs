using System.IO;

using HoneyGainGatherer.Core.Configuration;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Configuration
{
    /// <summary>
    /// Verifies the persistence of the gatherer settings.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreTests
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
        public void GivenAFreshStore_WhenLoading_ThenTheDeviceNameIsAbsent()
        {
            JsonSettingsStore store = CreateStore();

            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void GivenPersistedSettings_WhenLoading_ThenThePersistedValuesAreReturned()
        {
            JsonSettingsStore store = CreateStore();

            store.Save(new GathererSettings
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com",
                IsAutoStartEnabled = true,
                IsGatheringEnabled = true
            });

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(settings.OrchestratorApiKey, Is.EqualTo("Test1234!"));
                Assert.That(settings.OrchestratorUrl, Is.EqualTo("https://test.url.com"));
                Assert.That(settings.IsAutoStartEnabled, Is.True);
                Assert.That(settings.IsGatheringEnabled, Is.True);
            });
        }

        [Test]
        public void GivenAFileWithoutRegistryValues_WhenLoading_ThenTheRegistryDefaultsAreKept()
        {
            File.WriteAllText(
                Path.Combine(directory, "gatherer-settings.json"),
                "{ \"deviceName\": \"honey-gain-box\", \"orchestratorUrl\": \"https://test.url.com\" }");

            JsonSettingsStore store = CreateStore();
            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
            });
        }

        [Test]
        public void GivenAMalformedFile_WhenLoading_ThenTheDefaultsApply()
        {
            File.WriteAllText(Path.Combine(directory, "gatherer-settings.json"), "{ not json");

            JsonSettingsStore store = CreateStore();
            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void GivenAnIncompleteAccount_WhenCheckingCredentials_ThenCredentialsAreAbsent()
        {
            GathererSettings settings = new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = string.Empty,
                OrchestratorUrl = string.Empty
            };

            Assert.That(settings.HasCredentials, Is.False);
        }

        private JsonSettingsStore CreateStore()
            => new(directory, new GathererSettings());
    }
}
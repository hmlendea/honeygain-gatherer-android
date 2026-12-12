using System.IO;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises settings merge behaviour when persisted values are partial or unusual.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreMergeIntegrationTests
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
        public void GivenAFileWithOnlyADeviceName_WhenLoading_ThenTheTypeDefaultsFillEveryOmittedValue()
        {
            File.WriteAllText(store.FilePath, "{\"deviceName\":\"honey-gain-box\"}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
                Assert.That(settings.ImageRepository, Is.EqualTo("honeygain/honeygain"));
                Assert.That(settings.RegistryHost, Is.EqualTo("registry-1.docker.io"));
            });
        }

        [Test]
        public void GivenAFileWithOnlyADeviceName_WhenLoading_ThenOmittedBooleansFallBackToTheirTypeDefaults()
        {
            File.WriteAllText(store.FilePath, "{\"deviceName\":\"honey-gain-box\"}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.IsAutoStartEnabled, Is.False);
                Assert.That(settings.IsGatheringEnabled, Is.False);
            });
        }

        [Test]
        public void GivenAFileWithOnlyADeviceName_WhenLoading_ThenOmittedBoundsFallBackToTheirTypeDefaults()
        {
            File.WriteAllText(store.FilePath, "{\"deviceName\":\"honey-gain-box\"}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.MaximumLogLines, Is.EqualTo(400));
                Assert.That(settings.MaximumArchiveEntries, Is.EqualTo(200000));
                Assert.That(settings.MaximumExtractedBytes, Is.EqualTo(4294967296));
                Assert.That(settings.RetryIntervalMinutes, Is.EqualTo(10));
            });
        }

        [Test]
        public void GivenAnAbsentFile_WhenLoading_ThenTheStoreDefaultsSurviveUntouched()
        {
            GathererSettings defaults = new() { ImageTag = "6.13", MaximumLogLines = 16, IsGatheringEnabled = true };
            JsonSettingsStore defaultedStore = new(directory.Path, defaults);

            GathererSettings settings = defaultedStore.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.ImageTag, Is.EqualTo("6.13"));
                Assert.That(settings.MaximumLogLines, Is.EqualTo(16));
                Assert.That(settings.IsGatheringEnabled, Is.True);
            });
        }

        [Test]
        public void GivenAnEmptyPersistedRepository_WhenLoading_ThenTheTypeDefaultRepositoryIsRetained()
        {
            File.WriteAllText(store.FilePath, "{\"imageRepository\":\"\"}");

            Assert.That(store.Load().ImageRepository, Is.EqualTo("honeygain/honeygain"));
        }

        [Test]
        public void GivenAWhitespaceOnlyPersistedRegistryHost_WhenLoading_ThenTheTypeDefaultHostIsRetained()
        {
            File.WriteAllText(store.FilePath, "{\"registryHost\":\" \"}");

            Assert.That(store.Load().RegistryHost, Is.EqualTo("registry-1.docker.io"));
        }

        [Test]
        public void GivenPersistedTransientCredentials_WhenLoading_ThenTheTransientFieldsStayEmpty()
        {
            File.WriteAllText(store.FilePath, "{\"emailAddress\":\"test@example.com\",\"password\":\"Parola123!\"}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.EmailAddress, Is.Empty);
                Assert.That(settings.Password, Is.Empty);
            });
        }

        [Test]
        public void GivenPersistedBooleanValues_WhenLoading_ThenBothBooleanValuesAreMerged()
        {
            File.WriteAllText(store.FilePath, "{\"isAutoStartEnabled\":false,\"isGatheringEnabled\":true}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.IsAutoStartEnabled, Is.False);
                Assert.That(settings.IsGatheringEnabled, Is.True);
            });
        }

        [Test]
        public void GivenPersistedUnicodeText_WhenSavingAndLoading_ThenTheTextIsPreserved()
        {
            GathererSettings settings = new() { DeviceName = "dispozitiv-honey-gain" };

            store.Save(settings);

            Assert.That(store.Load().DeviceName, Is.EqualTo("dispozitiv-honey-gain"));
        }

        [Test]
        public void GivenAnExistingSettingsFile_WhenSavingNewValues_ThenTheOldJsonIsReplaced()
        {
            File.WriteAllText(store.FilePath, "{\"deviceName\":\"old-device\"}");
            store.Save(new GathererSettings { DeviceName = "new-device" });

            Assert.That(store.Load().DeviceName, Is.EqualTo("new-device"));
        }

        [Test]
        public void GivenASettingsFileWithNullStrings_WhenLoading_ThenTheTypeDefaultsFillThoseValues()
        {
            File.WriteAllText(store.FilePath, "{\"deviceName\":null,\"imageTag\":null}");

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.Null);
                Assert.That(settings.ImageTag, Is.EqualTo("latest"));
            });
        }
    }
}

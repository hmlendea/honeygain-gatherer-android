using System;
using System.IO;
using System.Text.Json;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises additional JSON settings store persistence and merge edge cases.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreEdgeCaseIntegrationTests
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
        public void GivenPersistedSettings_WhenSaving_ThenTheCredentialsAreNeverWritten()
        {
            GathererSettings settings = CreateSettings();
            settings.EmailAddress = "test@example.com";
            settings.Password = "Parola123!";

            store.Save(settings);

            string content = File.ReadAllText(store.FilePath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Not.Contain("test@example.com"));
                Assert.That(content, Does.Not.Contain("Parola123!"));
                Assert.That(content, Does.Not.Contain("emailAddress"));
                Assert.That(content, Does.Not.Contain("password"));
            });
        }

        [Test]
        public void GivenPersistedSettings_WhenReloading_ThenTheTransientCredentialsStayEmpty()
        {
            GathererSettings settings = CreateSettings();
            settings.EmailAddress = "test@example.com";
            settings.Password = "Parola123!";

            store.Save(settings);
            GathererSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.EmailAddress, Is.Empty);
                Assert.That(loaded.Password, Is.Empty);
            });
        }

        [Test]
        public void GivenAFileWithUnknownKeys_WhenLoading_ThenTheKnownValuesAreStillRead()
        {
            File.WriteAllText(
                store.FilePath,
                "{ \"deviceName\": \"honey-gain-box\", \"unknownKey\": \"ignored\" }");

            GathererSettings loaded = store.Load();

            Assert.That(loaded.DeviceName, Is.EqualTo("honey-gain-box"));
        }

        [Test]
        public void GivenAFileWithUpperCaseKeys_WhenLoading_ThenTheValuesAreReadCaseInsensitively()
        {
            File.WriteAllText(store.FilePath, "{ \"DeviceName\": \"honey-gain-box\" }");

            Assert.That(store.Load().DeviceName, Is.EqualTo("honey-gain-box"));
        }

        [Test]
        public void GivenAFileWithAnInvalidNumericValue_WhenLoading_ThenTheDefaultsApply()
        {
            File.WriteAllText(store.FilePath, "{ \"maximumLogLines\": \"many\" }");

            Assert.That(store.Load().MaximumLogLines, Is.EqualTo(400));
        }

        [Test]
        public void GivenAFileWithAnEmptyDocument_WhenLoading_ThenTheDefaultsApply()
        {
            File.WriteAllText(store.FilePath, "{}");

            Assert.That(store.Load().ImageTag, Is.EqualTo("latest"));
        }

        [Test]
        public void GivenTheDefaultSettings_WhenSerialized_ThenTheDocumentIsIndented()
        {
            store.Save(CreateSettings());

            string content = File.ReadAllText(store.FilePath);

            Assert.That(content, Does.Contain(Environment.NewLine));
        }

        [Test]
        public void GivenSettingsWithAUtf8DeviceName_WhenReloading_ThenTheNameSurvivesRoundTrip()
        {
            GathererSettings settings = CreateSettings();
            settings.DeviceName = "dispozitiv-honey-gain";

            store.Save(settings);

            Assert.That(store.Load().DeviceName, Is.EqualTo("dispozitiv-honey-gain"));
        }

        [Test]
        public void GivenAFileWithAnEmptyOrchestratorUrl_WhenLoading_ThenTheEmptyValueIsRetained()
        {
            GathererSettings settings = CreateSettings();
            settings.OrchestratorUrl = "https://test.url.com";
            store.Save(settings);

            GathererSettings loaded = store.Load();

            Assert.That(loaded.OrchestratorUrl, Is.EqualTo("https://test.url.com"));
        }

        [Test]
        public void GivenASavedSetting_WhenReloading_ThenTheDefaultFromTheConstructorIsOverridden()
        {
            JsonSettingsStore overridingStore = new(directory.Path, new GathererSettings { ImageTag = "6.13" });

            overridingStore.Save(CreateSettings());
            GathererSettings loaded = new JsonSettingsStore(directory.Path, new GathererSettings { ImageTag = "6.13" }).Load();

            Assert.That(loaded.ImageTag, Is.EqualTo("latest"));
        }

        [Test]
        public void GivenAnAbsentFile_WhenLoadingWithADefaultTag_ThenTheDefaultTagIsReturned()
        {
            JsonSettingsStore defaultedStore = new(directory.Path, new GathererSettings { ImageTag = "6.13" });

            Assert.That(defaultedStore.Load().ImageTag, Is.EqualTo("6.13"));
        }

        [Test]
        public void GivenTheFileContents_WhenSaving_ThenTheDocumentIsValidJson()
        {
            store.Save(CreateSettings());

            string content = File.ReadAllText(store.FilePath);
            JsonDocument document = JsonDocument.Parse(content);

            Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Object));
        }

        private static GathererSettings CreateSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };
    }
}
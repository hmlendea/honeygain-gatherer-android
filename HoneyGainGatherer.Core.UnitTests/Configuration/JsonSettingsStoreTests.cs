using System;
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
        public void Load_DoesNotInventADeviceName()
        {
            JsonSettingsStore store = CreateStore();

            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void Load_ReturnsThePersistedValues()
        {
            JsonSettingsStore store = CreateStore();

            store.Save(new GathererSettings
            {
                DeviceName = "honey-gain-box",
                EmailAddress = "john.doe@dummy-domain.com",
                Password = "Parola123!",
                IsAutoStartEnabled = true
            });

            GathererSettings settings = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.DeviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(settings.EmailAddress, Is.EqualTo("john.doe@dummy-domain.com"));
                Assert.That(settings.Password, Is.EqualTo("Parola123!"));
                Assert.That(settings.IsAutoStartEnabled, Is.True);
            });
        }

        [Test]
        public void Load_KeepsTheRegistryDefaultsWhenTheFileOmitsThem()
        {
            File.WriteAllText(
                Path.Combine(directory, "gatherer-settings.json"),
                "{ \"deviceName\": \"honey-gain-box\", \"emailAddress\": \"john.doe@dummy-domain.com\" }");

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
        public void Load_IgnoresAMalformedFile()
        {
            File.WriteAllText(Path.Combine(directory, "gatherer-settings.json"), "{ not json");

            JsonSettingsStore store = CreateStore();
            GathererSettings settings = store.Load();

            Assert.That(settings.DeviceName, Is.Empty);
        }

        [Test]
        public void HasCredentials_RequiresTheDeviceNameTheAddressAndThePassword()
        {
            GathererSettings settings = new()
            {
                DeviceName = "honey-gain-box",
                EmailAddress = string.Empty,
                Password = "Parola123!"
            };

            Assert.That(settings.HasCredentials, Is.False);
        }

        private JsonSettingsStore CreateStore()
            => new(directory, new GathererSettings());
    }
}
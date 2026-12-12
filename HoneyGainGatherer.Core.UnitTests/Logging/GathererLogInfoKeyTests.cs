using System.Collections.Generic;
using System.Linq;

using HoneyGainGatherer.Core.Logging;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Logging
{
    /// <summary>
    /// Verifies the names and the identity of the gatherer log keys.
    /// </summary>
    [TestFixture]
    public sealed class GathererLogInfoKeyTests
    {
        [TestCase("DeviceName")]
        [TestCase("EmailAddress")]
        [TestCase("Repository")]
        [TestCase("Tag")]
        [TestCase("Platform")]
        [TestCase("Digest")]
        [TestCase("Reference")]
        [TestCase("LayerCount")]
        [TestCase("LayerNumber")]
        [TestCase("ByteCount")]
        [TestCase("ExitCode")]
        [TestCase("RetryMinutes")]
        [TestCase("RemovedCount")]
        public void GivenAGathererLogInfoKey_WhenInspectingItsName_ThenThePropertyNameIsReturned(string expectedName)
        {
            Dictionary<string, string> names = new()
            {
                ["DeviceName"] = GathererLogInfoKey.DeviceName.Name,
                ["EmailAddress"] = GathererLogInfoKey.EmailAddress.Name,
                ["Repository"] = GathererLogInfoKey.Repository.Name,
                ["Tag"] = GathererLogInfoKey.Tag.Name,
                ["Platform"] = GathererLogInfoKey.Platform.Name,
                ["Digest"] = GathererLogInfoKey.Digest.Name,
                ["Reference"] = GathererLogInfoKey.Reference.Name,
                ["LayerCount"] = GathererLogInfoKey.LayerCount.Name,
                ["LayerNumber"] = GathererLogInfoKey.LayerNumber.Name,
                ["ByteCount"] = GathererLogInfoKey.ByteCount.Name,
                ["ExitCode"] = GathererLogInfoKey.ExitCode.Name,
                ["RetryMinutes"] = GathererLogInfoKey.RetryMinutes.Name,
                ["RemovedCount"] = GathererLogInfoKey.RemovedCount.Name
            };

            Assert.That(names[expectedName], Is.EqualTo(expectedName));
        }

        [Test]
        public void GivenEveryGathererLogInfoKey_WhenCollectingTheirNames_ThenAllNamesAreDistinct()
        {
            string[] names =
            [
                GathererLogInfoKey.DeviceName.Name,
                GathererLogInfoKey.EmailAddress.Name,
                GathererLogInfoKey.Repository.Name,
                GathererLogInfoKey.Tag.Name,
                GathererLogInfoKey.Platform.Name,
                GathererLogInfoKey.Digest.Name,
                GathererLogInfoKey.Reference.Name,
                GathererLogInfoKey.LayerCount.Name,
                GathererLogInfoKey.LayerNumber.Name,
                GathererLogInfoKey.ByteCount.Name,
                GathererLogInfoKey.ExitCode.Name,
                GathererLogInfoKey.RetryMinutes.Name,
                GathererLogInfoKey.RemovedCount.Name
            ];

            Assert.Multiple(() =>
            {
                Assert.That(names, Has.All.Not.Empty);
                Assert.That(names, Has.Exactly(13).Items);
                Assert.That(names, Is.Unique);
                Assert.That(names.Distinct().Count(), Is.EqualTo(13));
            });
        }

        [Test]
        public void GivenTheSameLogInfoKey_WhenReadingItTwice_ThenTheNamesAreEqual()
        {
            Assert.Multiple(() =>
            {
                Assert.That(GathererLogInfoKey.Digest.Name, Is.EqualTo(GathererLogInfoKey.Digest.Name));
                Assert.That(GathererLogInfoKey.LayerCount.Name, Is.EqualTo(GathererLogInfoKey.LayerCount.Name));
            });
        }

        [Test]
        public void GivenAGathererLogInfoKey_WhenInspectingItsType_ThenItDerivesFromLogInfoKey()
        {
            Assert.That(GathererLogInfoKey.Digest, Is.InstanceOf<NuciLog.Core.LogInfoKey>());
        }
    }
}

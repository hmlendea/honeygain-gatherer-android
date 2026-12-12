using System.Collections.Generic;
using System.Linq;

using HoneyGainGatherer.Core.Logging;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Logging
{
    /// <summary>
    /// Verifies the names and the identity of the gatherer operations.
    /// </summary>
    [TestFixture]
    public sealed class GathererOperationTests
    {
        [TestCase("Gatherer")]
        [TestCase("AccountRetrieval")]
        [TestCase("ImageResolution")]
        [TestCase("ImageDownload")]
        [TestCase("ImageExecution")]
        [TestCase("ImageRetention")]
        public void GivenAGathererOperation_WhenInspectingItsName_ThenTheDocumentedNameIsReturned(string expectedName)
        {
            Dictionary<string, string> names = new()
            {
                ["Gatherer"] = GathererOperation.Gatherer.Name,
                ["AccountRetrieval"] = GathererOperation.AccountRetrieval.Name,
                ["ImageResolution"] = GathererOperation.ImageResolution.Name,
                ["ImageDownload"] = GathererOperation.ImageDownload.Name,
                ["ImageExecution"] = GathererOperation.ImageExecution.Name,
                ["ImageRetention"] = GathererOperation.ImageRetention.Name
            };

            Assert.That(names[expectedName], Is.EqualTo(expectedName));
        }

        [Test]
        public void GivenEveryGathererOperation_WhenCollectingTheirNames_ThenAllNamesAreDistinct()
        {
            string[] names =
            [
                GathererOperation.Gatherer.Name,
                GathererOperation.AccountRetrieval.Name,
                GathererOperation.ImageResolution.Name,
                GathererOperation.ImageDownload.Name,
                GathererOperation.ImageExecution.Name,
                GathererOperation.ImageRetention.Name
            ];

            Assert.Multiple(() =>
            {
                Assert.That(names, Has.All.Not.Empty);
                Assert.That(names, Is.Unique);
                Assert.That(names.Distinct().Count(), Is.EqualTo(6));
            });
        }

        [Test]
        public void GivenTheSameOperation_WhenReadTwice_ThenTheNamesAreEqual()
        {
            Assert.Multiple(() =>
            {
                Assert.That(GathererOperation.Gatherer.Name, Is.EqualTo(GathererOperation.Gatherer.Name));
                Assert.That(GathererOperation.ImageDownload.Name, Is.EqualTo(GathererOperation.ImageDownload.Name));
            });
        }

        [Test]
        public void GivenAGathererOperation_WhenInspectingItsType_ThenItDerivesFromOperation()
        {
            Assert.That(GathererOperation.Gatherer, Is.InstanceOf<NuciLog.Core.Operation>());
        }
    }
}

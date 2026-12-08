using System;
using System.IO;

using HoneyGainGatherer.Core.Logging;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Logging
{
    /// <summary>
    /// Verifies the progress that the gatherer log publishes.
    /// </summary>
    [TestFixture]
    public sealed class GathererLogTests
    {
        private string directory = string.Empty;
        private GathererLog log = null!;
        private GathererProgress? lastProgress;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            log = new GathererLog(directory);
            lastProgress = null;

            log.ProgressChanged += (sender, progress) => lastProgress = progress;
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
        public void ReportProgress_PublishesTheMessageAndTheFraction()
        {
            log.ReportProgress("Downloading layer 2 of 7.", 0.5);

            Assert.Multiple(() =>
            {
                Assert.That(lastProgress, Is.Not.Null);
                Assert.That(lastProgress!.Message, Is.EqualTo("Downloading layer 2 of 7."));
                Assert.That(lastProgress.Fraction, Is.EqualTo(0.5));
            });
        }

        [Test]
        public void ReportProgress_PublishesAnIndeterminateFraction()
        {
            log.ReportProgress("Resolving the image.");

            Assert.Multiple(() =>
            {
                Assert.That(lastProgress, Is.Not.Null);
                Assert.That(lastProgress!.Fraction, Is.Null);
            });
        }

        [TestCase(-1, 0)]
        [TestCase(2, 1)]
        [TestCase(0.25, 0.25)]
        public void ReportProgress_ClampsTheFraction(double supplied, double expected)
        {
            log.ReportProgress("Extracting.", supplied);

            Assert.That(lastProgress!.Fraction, Is.EqualTo(expected));
        }

        [Test]
        public void ReportProgress_AppendsTheMessageToTheLogFile()
        {
            log.ReportProgress("The latest image digest is sha256:abc.", 0);

            string path = Path.Combine(directory, "gatherer.log");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(path), Is.True);
                Assert.That(File.ReadAllText(path), Does.Contain("The latest image digest is sha256:abc."));
            });
        }
    }
}
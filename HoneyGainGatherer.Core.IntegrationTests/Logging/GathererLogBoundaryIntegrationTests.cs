using System;
using System.IO;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Logging;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Logging
{
    /// <summary>
    /// Exercises logging overloads and progress-event behaviour through NuciLog.
    /// </summary>
    [TestFixture]
    public sealed class GathererLogBoundaryIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private GathererLog log = null!;
        private string logPath = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            logPath = directory.Combine("logs", "gatherer.log");
            log = new GathererLog(new NuciLogger(new NuciLoggerSettings
            {
                IsFileOutputEnabled = true,
                IsWriteFailureTolerated = true,
                LogFilePath = logPath,
                MinimumLevel = LogLevel.Info
            }));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnInfoLineWithDetails_WhenWritten_ThenTheDetailIsRecorded()
        {
            log.WriteInfo(GathererOperation.Gatherer, "Info", new LogInfo(GathererLogInfoKey.Tag, "latest"));

            Assert.That(File.ReadAllText(logPath), Does.Contain("latest"));
        }

        [Test]
        public void GivenAWarningLineWithDetails_WhenWritten_ThenTheDetailIsRecorded()
        {
            log.WriteWarning(GathererOperation.Gatherer, "Warning", new LogInfo(GathererLogInfoKey.ExitCode, 613));

            Assert.That(File.ReadAllText(logPath), Does.Contain("613"));
        }

        [Test]
        public void GivenAnErrorLineWithSeveralDetails_WhenWritten_ThenEveryDetailIsRecorded()
        {
            log.WriteError(
                GathererOperation.Gatherer,
                "Error",
                new LogInfo(GathererLogInfoKey.Tag, "latest"),
                new LogInfo(GathererLogInfoKey.LayerCount, 8));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("latest"));
                Assert.That(content, Does.Contain("8"));
            });
        }

        [Test]
        public void GivenAProgressReportWithDetails_WhenPublished_ThenTheDetailsAndEventAreBothProduced()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(
                GathererOperation.ImageDownload,
                "Downloading",
                new LogInfo(GathererLogInfoKey.LayerNumber, 1));

            Assert.Multiple(() =>
            {
                Assert.That(progress?.Message, Is.EqualTo("Downloading"));
                Assert.That(File.ReadAllText(logPath), Does.Contain("LayerNumber"));
            });
        }

        [Test]
        public void GivenANegativeFraction_WhenPublished_ThenTheEventFractionIsZero()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(GathererOperation.Gatherer, "Progress", -1d);

            Assert.That(progress?.Fraction, Is.EqualTo(0d));
        }

        [Test]
        public void GivenAFractionAboveOne_WhenPublished_ThenTheEventFractionIsOne()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(GathererOperation.Gatherer, "Progress", 2d);

            Assert.That(progress?.Fraction, Is.EqualTo(1d));
        }

        [Test]
        public void GivenAnInfiniteFraction_WhenPublished_ThenTheEventFractionIsOne()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(GathererOperation.Gatherer, "Progress", double.PositiveInfinity);

            Assert.That(progress?.Fraction, Is.EqualTo(1d));
        }

        [Test]
        public void GivenANegativeInfiniteFraction_WhenPublished_ThenTheEventFractionIsZero()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(GathererOperation.Gatherer, "Progress", double.NegativeInfinity);

            Assert.That(progress?.Fraction, Is.EqualTo(0d));
        }

        [Test]
        public void GivenANanFraction_WhenPublished_ThenTheEventFractionIsNan()
        {
            GathererProgress? progress = null;
            log.ProgressChanged += (sender, value) => progress = value;

            log.ReportProgress(GathererOperation.Gatherer, "Progress", double.NaN);

            Assert.That(double.IsNaN(progress?.Fraction ?? 0d), Is.True);
        }

        [Test]
        public void GivenSeveralSubscribers_WhenProgressIsPublished_ThenEverySubscriberIsCalled()
        {
            int firstCount = 0;
            int secondCount = 0;
            log.ProgressChanged += (sender, value) => firstCount++;
            log.ProgressChanged += (sender, value) => secondCount++;

            log.ReportProgress(GathererOperation.Gatherer, "Progress");

            Assert.Multiple(() =>
            {
                Assert.That(firstCount, Is.EqualTo(1));
                Assert.That(secondCount, Is.EqualTo(1));
            });
        }
    }
}

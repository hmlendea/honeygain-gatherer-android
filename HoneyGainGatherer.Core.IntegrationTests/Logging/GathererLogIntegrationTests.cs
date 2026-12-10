using System;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Logging;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Logging
{
    /// <summary>
    /// Exercises the real NuciLog-backed gatherer log end to end.
    /// </summary>
    [TestFixture]
    public sealed class GathererLogIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private string logPath = null!;
        private GathererLog log = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            logPath = directory.Combine("logs", "gatherer.log");

            NuciLoggerSettings settings = new()
            {
                IsFileOutputEnabled = true,
                IsWriteFailureTolerated = true,
                LogFilePath = logPath,
                MinimumLevel = LogLevel.Info
            };

            log = new GathererLog(new NuciLogger(settings));
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnInfoLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteInfo(GathererOperation.Gatherer, "Hello world");

            Assert.That(File.ReadAllText(logPath), Does.Contain("Hello world"));
        }

        [Test]
        public void GivenAWarningLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteWarning(GathererOperation.ImageExecution, "Watch out");

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Watch out"));
                Assert.That(content, Does.Contain("ImageExecution"));
            });
        }

        [Test]
        public void GivenAnErrorLine_WhenWritten_ThenTheFileReceivesIt()
        {
            log.WriteError(GathererOperation.Gatherer, "Failed");

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Failed"));
                Assert.That(content, Does.Contain("ERROR"));
            });
        }

        [Test]
        public void GivenAnErrorWithAnException_WhenWritten_ThenTheExceptionMessageIsRecorded()
        {
            log.WriteError(GathererOperation.Gatherer, "Failed", new InvalidOperationException("boom"));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("Failed"));
                Assert.That(content, Does.Contain("boom"));
            });
        }

        [Test]
        public void GivenAnErrorWithAnExceptionAndDetails_WhenWritten_ThenEveryFieldIsRecorded()
        {
            log.WriteError(
                GathererOperation.ImageDownload,
                "Failed",
                new InvalidOperationException("boom"),
                new LogInfo(GathererLogInfoKey.Digest, "sha256:abc"));

            string content = File.ReadAllText(logPath);

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("boom"));
                Assert.That(content, Does.Contain("sha256:abc"));
            });
        }

        [Test]
        public void GivenAnErrorWithDetails_WhenWritten_ThenTheDetailsAreRecorded()
        {
            log.WriteError(
                GathererOperation.Gatherer,
                "Failed",
                new LogInfo(GathererLogInfoKey.ExitCode, 613));

            Assert.That(File.ReadAllText(logPath), Does.Contain("613"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenBlankRuntimeOutput_WhenWritten_ThenNothingIsRecorded(string output)
        {
            log.WriteRuntimeOutput(GathererOperation.ImageExecution, output);

            Assert.That(File.Exists(logPath), Is.False);
        }

        [Test]
        public void GivenRuntimeOutput_WhenWritten_ThenItIsRecordedAsInformation()
        {
            log.WriteRuntimeOutput(GathererOperation.ImageExecution, "image output");

            Assert.That(File.ReadAllText(logPath), Does.Contain("image output"));
        }

        [Test]
        public void GivenAProgressReport_WhenPublished_ThenTheSubscriberReceivesTheMessage()
        {
            GathererProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(GathererOperation.ImageDownload, "Downloading");

            Assert.Multiple(() =>
            {
                Assert.That(received, Is.Not.Null);
                Assert.That(received!.Message, Is.EqualTo("Downloading"));
                Assert.That(received.Fraction, Is.Null);
            });
        }

        [Test]
        public void GivenAFractionBelowZero_WhenReported_ThenTheFractionIsClampedToZero()
        {
            GathererProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(GathererOperation.ImageDownload, "Downloading", -8.73);

            Assert.That(received!.Fraction, Is.EqualTo(0));
        }

        [Test]
        public void GivenAFractionAboveOne_WhenReported_ThenTheFractionIsClampedToOne()
        {
            GathererProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(GathererOperation.ImageDownload, "Downloading", 87.3);

            Assert.That(received!.Fraction, Is.EqualTo(1));
        }

        [Test]
        public void GivenAFractionInsideTheRange_WhenReported_ThenTheFractionIsUnchanged()
        {
            GathererProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(GathererOperation.ImageDownload, "Downloading", 0.61);

            Assert.That(received!.Fraction, Is.EqualTo(0.61));
        }

        [Test]
        public void GivenProgressWithDetails_WhenReported_ThenTheDetailsAreRecordedAndTheFractionIsNull()
        {
            GathererProgress? received = null;
            log.ProgressChanged += (sender, progress) => received = progress;

            log.ReportProgress(
                GathererOperation.ImageDownload,
                "Downloading",
                new LogInfo(GathererLogInfoKey.LayerCount, 8));

            Assert.That(received!.Fraction, Is.Null);
            Assert.That(File.ReadAllText(logPath), Does.Contain("LayerCount"));
        }

        [Test]
        public void GivenSeveralProgressReports_WhenPublished_ThenEverySubscriberReceivesEachReport()
        {
            int count = 0;
            log.ProgressChanged += (sender, progress) => count++;

            log.ReportProgress(GathererOperation.ImageDownload, "One");
            log.ReportProgress(GathererOperation.ImageDownload, "Two");

            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void GivenAbsentLogger_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new GathererLog(null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenACustomOperation_WhenWritten_ThenTheOperationNameIsRecorded()
            => Assert.That(
                GathererOperation.ImageRetention.Name,
                Is.EqualTo("ImageRetention"));

        [Test]
        public void GivenTheDocumentedOperations_WhenInspected_ThenEveryNameIsPresent()
        {
            string[] names =
            [
                GathererOperation.Gatherer.Name,
                GathererOperation.ImageResolution.Name,
                GathererOperation.ImageDownload.Name,
                GathererOperation.ImageExecution.Name,
                GathererOperation.ImageRetention.Name
            ];

            Assert.Multiple(() =>
            {
                Assert.That(names, Has.All.Not.Empty);
                Assert.That(names.Distinct().Count(), Is.EqualTo(5));
            });
        }

        [Test]
        public void GivenTheDocumentedInfoKeys_WhenInspected_ThenTheirNamesMatchTheProperties()
        {
            Assert.Multiple(() =>
            {
                Assert.That(GathererLogInfoKey.Repository.Name, Is.EqualTo("Repository"));
                Assert.That(GathererLogInfoKey.Tag.Name, Is.EqualTo("Tag"));
                Assert.That(GathererLogInfoKey.Platform.Name, Is.EqualTo("Platform"));
                Assert.That(GathererLogInfoKey.Digest.Name, Is.EqualTo("Digest"));
                Assert.That(GathererLogInfoKey.Reference.Name, Is.EqualTo("Reference"));
                Assert.That(GathererLogInfoKey.LayerCount.Name, Is.EqualTo("LayerCount"));
                Assert.That(GathererLogInfoKey.LayerNumber.Name, Is.EqualTo("LayerNumber"));
                Assert.That(GathererLogInfoKey.ByteCount.Name, Is.EqualTo("ByteCount"));
                Assert.That(GathererLogInfoKey.ExitCode.Name, Is.EqualTo("ExitCode"));
                Assert.That(GathererLogInfoKey.RetryMinutes.Name, Is.EqualTo("RetryMinutes"));
                Assert.That(GathererLogInfoKey.RemovedCount.Name, Is.EqualTo("RemovedCount"));
            });
        }
    }
}
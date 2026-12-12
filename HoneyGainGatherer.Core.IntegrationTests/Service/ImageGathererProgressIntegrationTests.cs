using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the progress reports that one gatherer run publishes.
    /// </summary>
    [TestFixture]
    public sealed class ImageGathererProgressIntegrationTests : IntegrationTestFixture
    {
        private const string Digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private TemporaryDirectory directory = null!;
        private GathererPaths paths = null!;
        private RecordingGathererLog log = null!;
        private ImageGatherer gatherer = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            paths = new GathererPaths(directory.Path);
            log = new RecordingGathererLog();
            gatherer = CreateGatherer(CreateSingleLayerManifest());
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheFirstReportResolvesTheImage()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(log.ProgressReports[0].Message, Does.Contain("Resolving"));
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheLastReportRunsTheImage()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(log.ProgressReports[^1].Message, Does.Contain("Running the image"));
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheFirstReportHasNoFraction()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(log.ProgressReports[0].Fraction, Is.Null);
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheDigestReportHasFractionZero()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            GathererProgress digestReport = log.ProgressReports
                .First(progress => progress.Message.Contains("latest image digest", StringComparison.Ordinal));

            Assert.That(digestReport.Fraction, Is.EqualTo(0d));
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheExtractionCompletionReportHasFractionOne()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            GathererProgress completion = log.ProgressReports
                .First(progress => progress.Message.Contains("extracted to", StringComparison.Ordinal));

            Assert.That(completion.Fraction, Is.EqualTo(1d));
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheExecutionReportHasNoFraction()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            GathererProgress execution = log.ProgressReports
                .First(progress => progress.Message.Contains("Running the image", StringComparison.Ordinal));

            Assert.That(execution.Fraction, Is.Null);
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheRepositoryAndTagAreReportedInTheFirstStep()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            RecordedLogEntry resolving = log.Entries
                .First(entry => entry.Message.Contains("Resolving", StringComparison.Ordinal));

            Assert.Multiple(() =>
            {
                Assert.That(GetDetailValue(resolving, "Repository"), Is.EqualTo("honeygain/honeygain"));
                Assert.That(GetDetailValue(resolving, "Tag"), Is.EqualTo("latest"));
            });
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenThePlatformIsReportedInTheFirstStep()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            RecordedLogEntry resolving = log.Entries
                .First(entry => entry.Message.Contains("Resolving", StringComparison.Ordinal));

            Assert.That(GetDetailValue(resolving, "Platform"), Is.EqualTo(PlatformLabel));
        }

        [Test]
        public async Task GivenAMultiLayerImage_WhenObservingProgress_ThenEveryLayerReportsItsNumberAndCount()
        {
            gatherer = CreateGatherer(CreateTwoLayerManifest());

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            RecordedLogEntry[] layers = log.Entries
                .Where(entry =>
                    entry.Operation.Name == "ImageDownload" &&
                    entry.Message.Contains("Downloading layer", StringComparison.Ordinal))
                .ToArray();

            Assert.Multiple(() =>
            {
                Assert.That(layers, Has.Length.EqualTo(2));
                Assert.That(GetDetailValue(layers[0], "LayerNumber"), Is.EqualTo("1"));
                Assert.That(GetDetailValue(layers[1], "LayerNumber"), Is.EqualTo("2"));
                Assert.That(GetDetailValue(layers[0], "LayerCount"), Is.EqualTo("2"));
                Assert.That(GetDetailValue(layers[1], "LayerCount"), Is.EqualTo("2"));
            });
        }

        [Test]
        public async Task GivenAMultiLayerImage_WhenObservingProgress_ThenEveryLayerReportsItsReference()
        {
            gatherer = CreateGatherer(CreateTwoLayerManifest());

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            RecordedLogEntry[] layers = log.Entries
                .Where(entry =>
                    entry.Operation.Name == "ImageDownload" &&
                    entry.Message.Contains("Downloading layer", StringComparison.Ordinal))
                .ToArray();

            Assert.Multiple(() =>
            {
                Assert.That(GetDetailValue(layers[0], "Reference"), Is.EqualTo("sha256:first"));
                Assert.That(GetDetailValue(layers[1], "Reference"), Is.EqualTo("sha256:second"));
            });
        }

        [Test]
        public async Task GivenAWholeRun_WhenObservingProgress_ThenTheDownloadFractionsAreNonDecreasing()
        {
            gatherer = CreateGatherer(CreateTwoLayerManifest());

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            double[] fractions = log.ProgressReports
                .Where(progress =>
                    progress.Fraction is not null &&
                    progress.Message.Contains("Downloading layer", StringComparison.Ordinal))
                .Select(progress => progress.Fraction!.Value)
                .ToArray();

            Assert.That(fractions, Is.Not.Empty);

            for (int index = 1; index < fractions.Length; index++)
            {
                Assert.That(fractions[index], Is.GreaterThanOrEqualTo(fractions[index - 1]));
            }
        }

        [Test]
        public async Task GivenAnAlreadyExtractedImage_WhenObservingProgress_ThenTheDownloadSkippedReportHasFractionOne()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            GathererProgress skipped = log.ProgressReports
                .Last(progress => progress.Message.Contains("skipped", StringComparison.Ordinal));

            Assert.That(skipped.Fraction, Is.EqualTo(1d));
        }

        private ImageGatherer CreateGatherer(string manifestPayload)
            => new(
                new StubRegistryClient(
                    "anonymous-token",
                    CreateManifest(Digest, manifestPayload),
                    [1, 2, 3]),
                new RecordingImageExtractor("app/honeygain", 613, null, int.MaxValue, null),
                new StubRuntimeExecutor(false, 0, null),
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private static string CreateSingleLayerManifest()
            => "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\"," +
                "\"digest\":\"sha256:layer\",\"size\":613}]}";

        private static string CreateTwoLayerManifest()
            => "{\"schemaVersion\":2,\"layers\":[" +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:first\",\"size\":100}," +
                "{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"sha256:second\",\"size\":200}]}";
    }
}

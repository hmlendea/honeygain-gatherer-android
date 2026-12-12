using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the interaction between one gatherer run, the stored image inventory, and the active pointer.
    /// </summary>
    [TestFixture]
    public sealed class ImageGathererRetentionIntegrationTests : IntegrationTestFixture
    {
        private const string Digest = "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string OlderDigest = "sha256:fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";
        private const string OldestDigest = "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418";

        private TemporaryDirectory directory = null!;
        private GathererPaths paths = null!;
        private RecordingGathererLog log = null!;
        private RecordingImageExtractor extractor = null!;
        private ImageGatherer gatherer = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            paths = new GathererPaths(directory.Path);
            log = new RecordingGathererLog();
            extractor = new RecordingImageExtractor("app/honeygain", 613, null, int.MaxValue, null);

            gatherer = CreateGatherer();
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheInventoryReportsExactlyOneImage()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            LocalImageInventory inventory = new(paths);

            Assert.That(
                inventory.GetAll().Select(image => image.Label),
                Is.EqualTo(new[] { GathererPaths.CreateImageDirectoryName(PlatformLabel, Digest) }));
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheStoredImageIsCompleteAndActive()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            LocalImage image = new LocalImageInventory(paths).GetAll().Single();

            Assert.Multiple(() =>
            {
                Assert.That(image.IsComplete, Is.True);
                Assert.That(image.IsActive, Is.True);
            });
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheEffectiveImageMatchesTheStoredImage()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            LocalImageInventory inventory = new(paths);
            LocalImage? effective = inventory.GetEffectiveImage();

            Assert.That(effective?.Label, Is.EqualTo(inventory.GetAll().Single().Label));
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheExtractionTargetsTheRuntimeRootOfTheImageDirectory()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                extractor.Calls.Single().RuntimeRoot,
                Is.EqualTo(GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(PlatformLabel, Digest))));
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheStoredImageSizeMatchesTheWrittenEntryPoint()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(new LocalImageInventory(paths).GetAll().Single().SizeInBytes, Is.EqualTo(6));
        }

        [Test]
        public async Task GivenANewImage_WhenRunning_ThenTheImageDirectoryNameCarriesThePlatformWithoutTheDigestPrefix()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            string label = new LocalImageInventory(paths).GetAll().Single().Label;

            Assert.Multiple(() =>
            {
                Assert.That(label, Does.StartWith(string.Concat(PlatformLabel, "-")));
                Assert.That(label, Does.Not.Contain(":"));
                Assert.That(label, Does.Not.Contain("sha256"));
            });
        }

        [Test]
        public async Task GivenAStoredOlderImage_WhenANewerImageRuns_ThenOnlyTheNewestImageRemains()
        {
            CreateStoredImage(OlderDigest, true);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                new LocalImageInventory(paths).GetAll().Select(image => image.Label),
                Is.EqualTo(new[] { GathererPaths.CreateImageDirectoryName(PlatformLabel, Digest) }));
        }

        [Test]
        public async Task GivenAStoredOlderImage_WhenANewerImageRuns_ThenTheRemovalIsReportedInTheLog()
        {
            CreateStoredImage(OlderDigest, true);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                log.Entries.Any(entry =>
                    entry.Operation.Name == "ImageRetention" && GetDetailValue(entry, "RemovedCount") == "1"),
                Is.True);
        }

        [Test]
        public async Task GivenAStoredOlderImage_WhenANewerImageRuns_ThenThePointerTargetsTheNewestImage()
        {
            CreateStoredImage(OlderDigest, true);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                File.ReadAllText(paths.CurrentImagePointerPath),
                Is.EqualTo(paths.GetImageDirectory(PlatformLabel, Digest)));
        }

        [Test]
        public async Task GivenTwoSupersededImages_WhenANewerImageRuns_ThenBothOlderImagesAreRemoved()
        {
            CreateStoredImage(OlderDigest, true);
            CreateStoredImage(OldestDigest, true);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(new LocalImageInventory(paths).GetAll(), Has.Count.EqualTo(1));
                Assert.That(Directory.Exists(paths.GetImageDirectory(PlatformLabel, OlderDigest)), Is.False);
                Assert.That(Directory.Exists(paths.GetImageDirectory(PlatformLabel, OldestDigest)), Is.False);
            });
        }

        [Test]
        public async Task GivenAStoredImageWithoutTheEntryPoint_WhenANewerImageRuns_ThenTheIncompleteImageIsRemoved()
        {
            CreateStoredImage(OlderDigest, false);

            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(Directory.Exists(paths.GetImageDirectory(PlatformLabel, OlderDigest)), Is.False);
        }

        [Test]
        public async Task GivenAnImageThatWasAlreadyExtracted_WhenRunningRepeatedly_ThenNoRemovalIsReported()
        {
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);
            await gatherer.RunAsync(ValidSettings, CancellationToken.None);

            Assert.That(
                log.Entries.Count(entry => entry.Operation.Name == "ImageRetention"),
                Is.Zero);
        }

        private ImageGatherer CreateGatherer()
            => new(
                new StubRegistryClient(
                    "anonymous-token",
                    CreateManifest(Digest, CreateSingleLayerManifest()),
                    [1, 2, 3]),
                extractor,
                new StubRuntimeExecutor(false, 0, null),
                log,
                paths,
                ArmPlatform,
                TimeSpan.FromMilliseconds(1));

        private string CreateStoredImage(string digest, bool isComplete)
        {
            string imageDirectory = paths.GetImageDirectory(PlatformLabel, digest);
            string runtimeRoot = GathererPaths.GetRuntimeRoot(imageDirectory);

            Directory.CreateDirectory(runtimeRoot);

            if (isComplete)
            {
                string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

                Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
                File.WriteAllText(entrypoint, "old");
            }

            return imageDirectory;
        }

        private static string CreateSingleLayerManifest()
            => "{\"schemaVersion\":2,\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\"," +
                "\"digest\":\"sha256:layer\",\"size\":613}]}";
    }
}

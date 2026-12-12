using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Storage;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the entry-type handling and the safety bounds of the image extractor.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorEdgeCaseTests
    {
        private string runtimeRoot = string.Empty;

        [SetUp]
        public void SetUp()
            => runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(runtimeRoot))
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        public async Task GivenADirectoryEntry_WhenExtractingTheLayer_ThenTheDirectoryIsCreated()
        {
            byte[] archive = LayerArchiveFactory.CreateLayerWithEntries(
                LayerArchiveFactory.CreateDirectoryEntry("app/"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(Directory.Exists(Path.Combine(runtimeRoot, "app")), Is.True);
        }

        [Test]
        public async Task GivenANestedEntry_WhenExtractingTheLayer_ThenEveryParentDirectoryIsCreated()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("a/b/c/file", "content"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "a", "b", "c", "file")), Is.EqualTo("content"));
        }

        [Test]
        public async Task GivenAHardLink_WhenExtractingTheLayer_ThenTheTargetContentIsCopied()
        {
            byte[] archive = LayerArchiveFactory.CreateLayerWithEntries(
                new System.Formats.Tar.PaxTarEntry(System.Formats.Tar.TarEntryType.RegularFile, "app/honeygain")
                {
                    DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("binary"))
                },
                LayerArchiveFactory.CreateHardLinkEntry("app/link", "app/honeygain"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "link")), Is.EqualTo("binary"));
            });
        }

        [Test]
        public async Task GivenAHardLinkToAnAbsentFile_WhenExtractingTheLayer_ThenTheLinkIsSkipped()
        {
            byte[] archive = LayerArchiveFactory.CreateLayerWithEntries(
                LayerArchiveFactory.CreateHardLinkEntry("app/link", "app/missing"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "link")), Is.False);
        }

        [Test]
        public async Task GivenALayerWithAnExistingFile_WhenExtractingTheLayer_ThenTheFileIsOverwritten()
        {
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "app"));
            File.WriteAllText(Path.Combine(runtimeRoot, "app", "honeygain"), "stale");

            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "fresh"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("fresh"));
        }

        [Test]
        public void GivenALayerThatCompressesTooHeavily_WhenExtractingTheLayer_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", new string('x', 4096)));

            ImageExtractor extractor = new(1048576, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    1,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.TypeOf<System.InvalidOperationException>());
        }

        [Test]
        public async Task GivenALayerWithoutACompressedSize_WhenExtractingTheLayer_ThenTheCompressionBoundIsSkipped()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", new string('x', 4096)));

            long extractedBytes = await ExtractAsync(archive, 0, false);

            Assert.That(extractedBytes, Is.EqualTo(4096));
        }

        [Test]
        public void GivenAnAlreadyCancelledToken_WhenExtractingTheLayer_ThenTheExtractionIsCancelled()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "binary"));
            ImageExtractor extractor = new(1048576, 1000);

            using CancellationTokenSource source = new();
            source.Cancel();

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    source.Token),
                Throws.InstanceOf<System.OperationCanceledException>());
        }

        [TestCase(0, 1000)]
        [TestCase(-1, 1000)]
        [TestCase(1048576, 0)]
        [TestCase(1048576, -1)]
        public void GivenAnInvalidConstructionLimit_WhenConstructingTheExtractor_ThenAnArgumentOutOfRangeExceptionIsThrown(
            long maximumExtractedBytes,
            int maximumArchiveEntries)
            => Assert.That(
                () => new ImageExtractor(maximumExtractedBytes, maximumArchiveEntries),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());

        [Test]
        public void GivenAnExtractor_WhenConvertingToItsString_ThenTheLimitsAreReported()
        {
            ImageExtractor extractor = new(613, 42);

            Assert.Multiple(() =>
            {
                Assert.That(extractor.ToString(), Does.Contain("MaximumExtractedBytes"));
                Assert.That(extractor.ToString(), Does.Contain("613"));
                Assert.That(extractor.ToString(), Does.Contain("42"));
            });
        }

        [Test]
        public void GivenMissingExtractionArguments_WhenExtracting_ThenTheyAreValidated()
        {
            ImageExtractor extractor = new(1048576, 1000);

            Assert.Multiple(() =>
            {
                Assert.That(
                    () => extractor.ExtractLayerAsync(null!, 0, false, runtimeRoot, CancellationToken.None),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => extractor.ExtractLayerAsync(new MemoryStream(), 0, false, " ", CancellationToken.None),
                    Throws.ArgumentException);
            });
        }

        private async Task<long> ExtractAsync(byte[] archive, long compressedSize, bool isGzip)
        {
            ImageExtractor extractor = new(1048576, 1000);

            return await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                isGzip,
                runtimeRoot,
                CancellationToken.None);
        }
    }
}

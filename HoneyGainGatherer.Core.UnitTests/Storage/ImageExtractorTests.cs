using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Storage;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the extraction of image layers.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorTests
    {
        private string runtimeRoot = string.Empty;

        [SetUp]
        public void SetUp()
        {
            runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(runtimeRoot))
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        public async Task ExtractLayerAsync_WritesARegularFile()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(("app/honeygain", "#!/bin/sh\n"));

            ImageExtractor extractor = new(1048576, 1000);
            long extractedBytes = await extractor
                .ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None);

            string path = Path.Combine(runtimeRoot, "app", "honeygain");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(path), Is.True);
                Assert.That(File.ReadAllText(path), Is.EqualTo("#!/bin/sh\n"));
                Assert.That(extractedBytes, Is.GreaterThan(0));
            });
        }

        [Test]
        public async Task ExtractLayerAsync_ExtractsAGzipLayer()
        {
            byte[] archive = LayerArchiveFactory.CreateGzipLayer(("app/honeygain", "binary"));

            ImageExtractor extractor = new(1048576, 1000);
            await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                true,
                runtimeRoot,
                CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public void ExtractLayerAsync_RejectsAnArchiveThatExceedsTheEntryLimit()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(("a", "1"), ("b", "2"), ("c", "3"));

            ImageExtractor extractor = new(1048576, 2);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void ExtractLayerAsync_RejectsAnArchiveThatExceedsTheSizeLimit()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(("a", new string('x', 4096)));

            ImageExtractor extractor = new(1024, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void ExtractLayerAsync_RejectsAnEntryOutsideTheRuntimeRoot()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(("../escaped", "content"));

            ImageExtractor extractor = new(1048576, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }
    }
}
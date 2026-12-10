using System;
using System.IO;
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
        public async Task GivenALayerWithARegularFile_WhenExtractingTheLayer_ThenTheFileIsWritten()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("app/honeygain", "#!/bin/sh\n"));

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
        public async Task GivenAGzipLayer_WhenExtractingTheLayer_ThenTheFileIsWritten()
        {
            byte[] archive = LayerArchiveFactory.CreateGzipLayer(new LayerEntry("app/honeygain", "binary"));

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
        public void GivenAnArchiveThatExceedsTheEntryLimit_WhenExtractingTheLayer_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(
                new LayerEntry("a", "1"),
                new LayerEntry("b", "2"),
                new LayerEntry("c", "3"));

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
        public void GivenAnArchiveThatExceedsTheSizeLimit_WhenExtractingTheLayer_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("a", new string('x', 4096)));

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
        public void GivenAnEntryOutsideTheRuntimeRoot_WhenExtractingTheLayer_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = LayerArchiveFactory.CreateLayer(new LayerEntry("../escaped", "content"));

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
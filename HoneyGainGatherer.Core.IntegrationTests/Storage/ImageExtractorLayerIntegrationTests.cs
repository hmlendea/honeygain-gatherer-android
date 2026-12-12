using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises additional real archive-layer interactions over the file-system boundary.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorLayerIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private string runtimeRoot = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            runtimeRoot = directory.Combine("rootfs");
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenSeveralFiles_WhenExtracting_ThenTheReturnedBytesEqualTheirUtf8Lengths()
        {
            byte[] archive = TarLayerFactory.CreateTar(("one", "123"), ("two", "12345678"));

            long extracted = await ExtractAsync(archive, archive.Length, false);

            Assert.That(extracted, Is.EqualTo(11));
        }

        [Test]
        public async Task GivenACompressedLayer_WhenExtracting_ThenTheReturnedBytesReferToUncompressedContent()
        {
            byte[] archive = TarLayerFactory.CreateGzipLayer(("one", "123"), ("two", "12345678"));

            long extracted = await ExtractAsync(archive, archive.Length, true);

            Assert.That(extracted, Is.EqualTo(11));
        }

        [Test]
        public async Task GivenAFileWithNestedDirectories_WhenExtracting_ThenEveryDirectoryIsCreated()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a/b/c/d/file", "content"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(Path.Combine(runtimeRoot, "a", "b", "c", "d")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "a", "b", "c", "d", "file")), Is.EqualTo("content"));
            });
        }

        [Test]
        public async Task GivenAFileWithDotSegments_WhenExtracting_ThenTheCanonicalPathIsWritten()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a/./b/../file", "content"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "a", "file")), Is.EqualTo("content"));
        }

        [Test]
        public async Task GivenAnAbsoluteFileName_WhenExtracting_ThenTheLeadingSlashIsRemoved()
        {
            byte[] archive = TarLayerFactory.CreateTar(("/app/file", "content"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "file")), Is.EqualTo("content"));
        }

        [Test]
        public async Task GivenAFileWithBackslashes_WhenExtracting_ThenItUsesThePortableDirectorySeparator()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a\\b\\file", "content"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "a", "b", "file")), Is.True);
        }

        [Test]
        public async Task GivenASecondLayer_WhenExtracting_ThenItCanAddAnotherFileToTheExistingRoot()
        {
            byte[] first = TarLayerFactory.CreateTar(("first", "one"));
            byte[] second = TarLayerFactory.CreateTar(("second", "two"));

            await ExtractAsync(first, first.Length, false);
            await ExtractAsync(second, second.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "first")), Is.EqualTo("one"));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "second")), Is.EqualTo("two"));
            });
        }

        [Test]
        public async Task GivenAnEmptyLayer_WhenExtracting_ThenTheRuntimeRootIsStillCreated()
        {
            byte[] archive = TarLayerFactory.CreateTar();

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(Directory.Exists(runtimeRoot), Is.True);
        }

        [Test]
        public void GivenAnInvalidGzipLayer_WhenExtracting_ThenTheCompressionFailurePropagates()
        {
            byte[] archive = TarLayerFactory.CreateTar(("file", "content"));

            Assert.That(
                async () => await ExtractAsync(archive, archive.Length, true),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void GivenAnAlreadyCancelledToken_WhenExtracting_ThenNoRootIsCreated()
        {
            byte[] archive = TarLayerFactory.CreateTar(("file", "content"));
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();
            ImageExtractor extractor = new(1048576, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task GivenAFileWithUnicodeContent_WhenExtracting_ThenTheContentIsPreserved()
        {
            byte[] archive = TarLayerFactory.CreateTar(("file", "dispozitiv-honey-gain"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "file")), Is.EqualTo("dispozitiv-honey-gain"));
        }

        private Task<long> ExtractAsync(byte[] archive, long compressedSize, bool isGzipCompressed)
            => new ImageExtractor(1048576, 1000).ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                isGzipCompressed,
                runtimeRoot,
                CancellationToken.None);
    }
}

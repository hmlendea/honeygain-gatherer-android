using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises the real tar and gzip extraction against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorIntegrationTests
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
        public async Task GivenAnUncompressedLayer_WhenExtracting_ThenTheFilesAppearOnDisk()
        {
            byte[] archive = CreateTarLayer(("app/honeygain", "binary"), ("etc/issue", "linux"));
            ImageExtractor extractor = new(1048576, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(extracted, Is.GreaterThan(0));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("binary"));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "etc", "issue")), Is.EqualTo("linux"));
            });
        }

        [Test]
        public async Task GivenAGzipLayer_WhenExtracting_ThenTheFilesAppearOnDisk()
        {
            byte[] archive = CreateGzipLayer(("app/honeygain", "binary"));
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
        public async Task GivenALayer_WhenExtractingTwice_ThenTheSecondExtractionOverwritesTheFirst()
        {
            ImageExtractor extractor = new(1048576, 1000);

            byte[] first = CreateTarLayer(("app/honeygain", "first"));
            await extractor.ExtractLayerAsync(new MemoryStream(first), first.Length, false, runtimeRoot, CancellationToken.None);

            byte[] second = CreateTarLayer(("app/honeygain", "second"));
            await extractor.ExtractLayerAsync(new MemoryStream(second), second.Length, false, runtimeRoot, CancellationToken.None);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("second"));
        }

        [Test]
        public async Task GivenALayerWithADirectoryEntry_WhenExtracting_ThenTheDirectoryIsCreated()
        {
            byte[] archive = CreateTarWithDirectory("app");
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            Assert.That(Directory.Exists(Path.Combine(runtimeRoot, "app")), Is.True);
        }

        [Test]
        public async Task GivenALayerWithOnlyDirectories_WhenExtracting_ThenNoFilesAreWritten()
        {
            byte[] archive = CreateTarWithDirectory("app");
            ImageExtractor extractor = new(1048576, 1000);

            long extracted = await extractor.ExtractLayerAsync(
                new MemoryStream(archive),
                archive.Length,
                false,
                runtimeRoot,
                CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(extracted, Is.Zero);
                Assert.That(Directory.GetFiles(runtimeRoot, "*", SearchOption.AllDirectories), Is.Empty);
            });
        }

        [Test]
        public void GivenAnArchiveThatExceedsTheEntryLimit_WhenExtracting_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = CreateTarLayer(("a", "1"), ("b", "2"), ("c", "3"));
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
        public void GivenAnArchiveAtTheEntryLimit_WhenExtracting_ThenNoExceptionIsThrown()
        {
            byte[] archive = CreateTarLayer(("a", "1"), ("b", "2"));
            ImageExtractor extractor = new(1048576, 2);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.Nothing);
        }

        [Test]
        public void GivenAnArchiveThatExceedsTheSizeLimit_WhenExtracting_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = CreateTarLayer(("a", new string('x', 4096)));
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

        [TestCase("../escaped")]
        [TestCase("../../escaped")]
        [TestCase("app/../../escaped")]
        public void GivenAnEntryThatEscapesTheRoot_WhenExtracting_ThenAnInvalidOperationExceptionIsThrown(string entryName)
        {
            byte[] archive = CreateTarLayer((entryName, "content"));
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

        [Test]
        public async Task GivenAnAbsoluteEntryName_WhenExtracting_ThenItIsRebasedInsideTheRoot()
        {
            byte[] archive = CreateTarLayer(("/etc/issue", "linux"));
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "etc", "issue")), Is.True);
        }

        [Test]
        public async Task GivenAnEntryWithBackslashes_WhenExtracting_ThenTheSeparatorsAreNormalised()
        {
            byte[] archive = CreateTarLayer(("app\\honeygain", "binary"));
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenALayerWithAHardLink_WhenExtracting_ThenTheContentIsCopied()
        {
            byte[] archive = CreateTarWithHardLink();
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
                Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain-link")), Is.True);
            });
        }

        [Test]
        public async Task GivenALayerWithARelativeSymbolicLink_WhenExtracting_ThenTheLinkIsCreated()
        {
            byte[] archive = CreateTarWithSymbolicLink("honeygain", "app/honeygain-link");
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            string linkPath = Path.Combine(runtimeRoot, "app", "honeygain-link");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(linkPath) || Directory.Exists(linkPath), Is.True);
                Assert.That(new FileInfo(linkPath).LinkTarget, Is.EqualTo("honeygain"));
            });
        }

        [Test]
        public async Task GivenALayerWithAnAbsoluteSymbolicLink_WhenExtracting_ThenTheLinkIsRetained()
        {
            byte[] archive = CreateTarWithSymbolicLink("/bin/sh", "app/sh-link");
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            string linkPath = Path.Combine(runtimeRoot, "app", "sh-link");

            Assert.That(new FileInfo(linkPath).LinkTarget, Is.EqualTo("/bin/sh"));
        }

        [Test]
        public async Task GivenAnEscapingRelativeSymbolicLink_WhenExtracting_ThenTheLinkIsSkipped()
        {
            byte[] archive = CreateTarWithSymbolicLink("../../escaped", "app/escaped-link");
            ImageExtractor extractor = new(1048576, 1000);

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, runtimeRoot, CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "escaped-link")), Is.False);
        }

        [Test]
        public async Task GivenALayerWithSpecialEntries_WhenExtracting_ThenTheyAreIgnored()
        {
            byte[] archive = CreateTarWithSpecialEntries();
            ImageExtractor extractor = new(1048576, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.Nothing);
        }

        [Test]
        public async Task GivenAGzipLayerThatCompressesVeryHeavily_WhenExtracting_ThenAnInvalidOperationExceptionIsThrown()
        {
            byte[] archive = CreateGzipLayer(("a", new string('x', 200000)));
            ImageExtractor extractor = new(1000000, 1000);

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    true,
                    runtimeRoot,
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenACancelledToken_WhenExtracting_ThenTheCancellationIsObserved()
        {
            byte[] archive = CreateTarLayer(("app/honeygain", "binary"));
            ImageExtractor extractor = new(1048576, 1000);

            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await extractor.ExtractLayerAsync(
                    new MemoryStream(archive),
                    archive.Length,
                    false,
                    runtimeRoot,
                    cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [TestCase(0, 1000)]
        [TestCase(-1, 1000)]
        [TestCase(1024, 0)]
        [TestCase(1024, -5)]
        public void GivenAnInvalidBound_WhenConstructing_ThenAnArgumentOutOfRangeExceptionIsThrown(
            long maximumExtractedBytes,
            int maximumArchiveEntries)
            => Assert.That(
                () => new ImageExtractor(maximumExtractedBytes, maximumArchiveEntries),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [Test]
        public void GivenAbsentArguments_WhenExtracting_ThenTheArgumentsAreValidated()
        {
            ImageExtractor extractor = new(1024, 10);

            Assert.Multiple(() =>
            {
                Assert.That(
                    async () => await extractor.ExtractLayerAsync(null!, 0, false, runtimeRoot, CancellationToken.None),
                    Throws.ArgumentNullException);
                Assert.That(
                    async () => await extractor.ExtractLayerAsync(new MemoryStream(), 0, false, "  ", CancellationToken.None),
                    Throws.ArgumentException);
            });
        }

        private static byte[] CreateTarLayer(params (string Name, string Content)[] entries)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                foreach ((string name, string content) in entries)
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
                    });
                }
            }

            return stream.ToArray();
        }

        private static byte[] CreateGzipLayer(params (string Name, string Content)[] entries)
        {
            byte[] archive = CreateTarLayer(entries);

            using MemoryStream compressed = new();

            using (GZipStream gzip = new(compressed, CompressionMode.Compress, true))
            {
                gzip.Write(archive);
            }

            return compressed.ToArray();
        }

        private static byte[] CreateTarWithDirectory(string directoryName)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, directoryName));
            }

            return stream.ToArray();
        }

        private static byte[] CreateTarWithHardLink()
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "app/honeygain")
                {
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes("binary"))
                });

                writer.WriteEntry(new PaxTarEntry(TarEntryType.HardLink, "app/honeygain-link")
                {
                    LinkName = "app/honeygain"
                });
            }

            return stream.ToArray();
        }

        private static byte[] CreateTarWithSymbolicLink(string linkTarget, string entryName)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, entryName)
                {
                    LinkName = linkTarget
                });
            }

            return stream.ToArray();
        }

        private static byte[] CreateTarWithSpecialEntries()
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.Fifo, "fifo"));
                writer.WriteEntry(new PaxTarEntry(TarEntryType.CharacterDevice, "character"));
                writer.WriteEntry(new PaxTarEntry(TarEntryType.BlockDevice, "block"));
            }

            return stream.ToArray();
        }
    }
}
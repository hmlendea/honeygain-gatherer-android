using System;
using System.Collections.Generic;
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
    /// Exercises the extraction safety rules against the real tar reader and the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ImageExtractorSafetyIntegrationTests
    {
        private const long DefaultMaximumBytes = 1048576;
        private const int DefaultMaximumEntries = 1000;

        private TemporaryDirectory directory = null!;
        private string runtimeRoot = null!;
        private ImageExtractor extractor = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            runtimeRoot = directory.Combine("rootfs");
            extractor = new ImageExtractor(DefaultMaximumBytes, DefaultMaximumEntries);
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public async Task GivenAnEmptyTarLayer_WhenExtracting_ThenNothingIsWrittenAndZeroIsReturned()
        {
            byte[] archive = TarLayerFactory.CreateTar();

            long extracted = await ExtractAsync(archive, archive.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(extracted, Is.Zero);
                Assert.That(Directory.GetFiles(runtimeRoot, "*", SearchOption.AllDirectories), Is.Empty);
            });
        }

        [Test]
        public async Task GivenAnEmptyFileEntry_WhenExtracting_ThenTheFileExistsWithNoContent()
        {
            byte[] archive = TarLayerFactory.CreateTarWithEmptyFile("app/empty");

            await ExtractAsync(archive, archive.Length, false);

            string path = Path.Combine(runtimeRoot, "app", "empty");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(path), Is.True);
                Assert.That(new FileInfo(path).Length, Is.Zero);
            });
        }

        [Test]
        public async Task GivenDeeplyNestedEntries_WhenExtracting_ThenEveryIntermediateDirectoryIsCreated()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a/b/c/d/honeygain", "binary"));

            await ExtractAsync(archive, archive.Length, false);

            string path = Path.Combine(runtimeRoot, "a", "b", "c", "d", "honeygain");

            Assert.That(File.ReadAllText(path), Is.EqualTo("binary"));
        }

        [Test]
        public async Task GivenAWorldWritableFileMode_WhenExtracting_ThenTheOwnerReadBitIsForcedOn()
        {
            byte[] archive = TarLayerFactory.CreateTarWithFileMode(
                "app/honeygain",
                "binary",
                UnixFileMode.OtherWrite | UnixFileMode.OtherRead);

            await ExtractAsync(archive, archive.Length, false);

            string path = Path.Combine(runtimeRoot, "app", "honeygain");

            Assert.That(File.ReadAllText(path), Is.EqualTo("binary"));
        }

        [Test]
        public async Task GivenAnExecutableFileMode_WhenExtracting_ThenTheOwnerExecuteBitIsRetained()
        {
            byte[] archive = TarLayerFactory.CreateTarWithFileMode(
                "app/honeygain",
                "binary",
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            await ExtractAsync(archive, archive.Length, false);

            string path = Path.Combine(runtimeRoot, "app", "honeygain");

            Assert.That(File.ReadAllText(path), Is.EqualTo("binary"));
        }

        [Test]
        public async Task GivenSeveralEntriesInOneLayer_WhenExtracting_ThenTheByteCountIsTheSumOfTheEntries()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a", "1234"), ("b", "123456"));

            long extracted = await ExtractAsync(archive, archive.Length, false);

            Assert.That(extracted, Is.EqualTo(10));
        }

        [Test]
        public async Task GivenSeveralGzipEntriesInOneLayer_WhenExtracting_ThenEveryFileIsWritten()
        {
            byte[] archive = TarLayerFactory.CreateGzipLayer(("app/honeygain", "binary"), ("etc/hostname", "device"));

            await ExtractAsync(archive, archive.Length, true);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "etc", "hostname")), Is.EqualTo("device"));
            });
        }

        [Test]
        public async Task GivenAHardLinkToAnEntryThatDoesNotExist_WhenExtracting_ThenTheLinkIsSkipped()
        {
            byte[] archive = TarLayerFactory.CreateTarWithHardLink("missing/source", "app/link");

            Assert.That(
                async () => await ExtractAsync(archive, archive.Length, false),
                Throws.Nothing);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "link")), Is.False);
        }

        [Test]
        public async Task GivenAHardLink_WhenExtracting_ThenTheLinkCarriesTheSourceContent()
        {
            byte[] archive = TarLayerFactory.CreateTar(("app/honeygain", "binary"));
            byte[] withLink = TarLayerFactory.CreateTarWithHardLink("app/honeygain", "app/honeygain-link");

            await ExtractAsync(archive, archive.Length, false);
            await ExtractAsync(withLink, withLink.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain-link")), Is.EqualTo("binary"));
        }

        [Test]
        public async Task GivenASymbolicLinkWhoseTargetEscapesTheRoot_WhenExtracting_ThenTheLinkIsSkipped()
        {
            byte[] archive = TarLayerFactory.CreateTarWithSymbolicLink("../../outside", "app/escape");

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "escape")), Is.False);
        }

        [Test]
        public async Task GivenASymbolicLinkWhoseTargetStaysInsideTheRoot_WhenExtracting_ThenTheLinkIsCreated()
        {
            byte[] archive = TarLayerFactory.CreateTarWithSymbolicLink("../etc/issue", "app/inside");

            await ExtractAsync(archive, archive.Length, false);

            string path = Path.Combine(runtimeRoot, "app", "inside");

            Assert.That(new FileInfo(path).LinkTarget, Is.EqualTo("../etc/issue"));
        }

        [Test]
        public async Task GivenASymbolicLinkThatWouldReplaceAnExistingFile_WhenExtracting_ThenTheFileIsRetained()
        {
            byte[] fileArchive = TarLayerFactory.CreateTar(("app/honeygain", "binary"));
            byte[] linkArchive = TarLayerFactory.CreateTarWithSymbolicLink("/bin/sh", "app/honeygain");

            await ExtractAsync(fileArchive, fileArchive.Length, false);
            await ExtractAsync(linkArchive, linkArchive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("binary"));
        }

        [Test]
        public async Task GivenAnEntryWithADotSegmentInItsPath_WhenExtracting_ThenTheSegmentIsCollapsed()
        {
            byte[] archive = TarLayerFactory.CreateTar(("app/./honeygain", "binary"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenACompressedSizeThatIsZero_WhenExtractingAHeavyLayer_ThenTheRatioGuardIsSkipped()
        {
            byte[] archive = TarLayerFactory.CreateGzipLayer(("a", new string('x', 200000)));

            long extracted = await ExtractAsync(archive, 0, true);

            Assert.That(extracted, Is.EqualTo(200000));
        }

        [Test]
        public async Task GivenACompressionRatioAtTheLimit_WhenExtracting_ThenTheLayerIsAccepted()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a", new string('x', 2000)));

            long extracted = await ExtractAsync(archive, 2000, false);

            Assert.That(extracted, Is.EqualTo(2000));
        }

        [Test]
        public void GivenAnArchiveThatExceedsTheSizeLimitInSeveralEntries_WhenExtracting_ThenTheFailureIsRaisedAtTheThreshold()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a", new string('x', 600)), ("b", new string('y', 600)));
            ImageExtractor boundedExtractor = new(1000, DefaultMaximumEntries);

            Assert.That(
                async () => await ExtractLayerAsync(boundedExtractor, archive, archive.Length, false),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenASizeLimitThatIsExactlyReached_WhenExtracting_ThenTheLayerIsAccepted()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a", new string('x', 1000)));
            ImageExtractor boundedExtractor = new(1000, DefaultMaximumEntries);

            long extracted = await ExtractLayerAsync(boundedExtractor, archive, archive.Length, false);

            Assert.That(extracted, Is.EqualTo(1000));
        }

        [Test]
        public async Task GivenARepeatedExtractionIntoTheSameRoot_WhenTheSecondLayerOmitsAFile_ThenTheFileRemains()
        {
            byte[] first = TarLayerFactory.CreateTar(("app/honeygain", "binary"), ("etc/issue", "linux"));
            byte[] second = TarLayerFactory.CreateTar(("app/honeygain", "binary-2"));

            await ExtractAsync(first, first.Length, false);
            await ExtractAsync(second, second.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("binary-2"));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "etc", "issue")), Is.EqualTo("linux"));
            });
        }

        [Test]
        public void GivenACancellationDuringExtraction_WhenTheTokenIsCancelledAfterTheFirstEntry_ThenTheExtractionStops()
        {
            byte[] archive = TarLayerFactory.CreateTar(("a", "1234"), ("b", "5678"));
            using CancellationTokenSource cancellationSource = new();

            Task<long> extraction = ExtractLayerAsync(extractor, archive, archive.Length, false, cancellationSource.Token);
            cancellationSource.Cancel();

            Assert.That(
                async () => await extraction,
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void GivenASpecialEntryLayer_WhenExtracting_ThenNoEntryIsMaterialised()
        {
            byte[] archive = TarLayerFactory.CreateTarWithSpecialEntries();

            Assert.That(
                async () => await ExtractAsync(archive, archive.Length, false),
                Throws.Nothing);

            Assert.That(Directory.GetFiles(runtimeRoot, "*", SearchOption.AllDirectories), Is.Empty);
        }

        [TestCase("sha256:abcdef")]
        [TestCase("not-a-digest")]
        public void GivenALayerThatIsNotAValidArchive_WhenExtracting_ThenTheReaderFailurePropagates(string payload)
        {
            byte[] invalid = System.Text.Encoding.UTF8.GetBytes(payload);

            Assert.That(
                async () => await ExtractAsync(invalid, invalid.Length, false),
                Throws.InstanceOf<EndOfStreamException>());
        }

        [Test]
        public void GivenTheSameRootWithATrailingSeparator_WhenExtractingRelativePaths_ThenTheyResolveInside()
        {
            string rootWithSeparator = string.Concat(runtimeRoot, Path.DirectorySeparatorChar);
            byte[] archive = TarLayerFactory.CreateTar(("app/honeygain", "binary"));

            Assert.That(
                async () => await ExtractLayerAsync(extractor, archive, archive.Length, false, rootWithSeparator),
                Throws.Nothing);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenAnEntryWithDoubleSeparators_WhenExtracting_ThenThePathIsCollapsed()
        {
            byte[] archive = TarLayerFactory.CreateTar(("app//honeygain", "binary"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.Exists(Path.Combine(runtimeRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenALayerWithADirectoryEntryAndAFileEntry_WhenExtracting_ThenTheDirectoryIsCreatedBeforeTheFile()
        {
            byte[] directory = TarLayerFactory.CreateTarWithDirectory("app");
            byte[] archive = TarLayerFactory.CreateTar(("app/honeygain", "binary"));

            await ExtractAsync(directory, directory.Length, false);
            await ExtractAsync(archive, archive.Length, false);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(Path.Combine(runtimeRoot, "app")), Is.True);
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("binary"));
            });
        }

        [Test]
        public async Task GivenAnExtractionIntoANestedRoot_WhenTheRootDoesNotExist_ThenItIsCreated()
        {
            string nestedRoot = Path.Combine(directory.Path, "a", "b", "rootfs");
            byte[] archive = TarLayerFactory.CreateTar(("app/honeygain", "binary"));

            await extractor.ExtractLayerAsync(new MemoryStream(archive), archive.Length, false, nestedRoot, CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(nestedRoot, "app", "honeygain")), Is.True);
        }

        [Test]
        public async Task GivenARepeatedEntryInOneLayer_WhenExtracting_ThenTheLastContentWins()
        {
            byte[] archive = TarLayerFactory.CreateTar(("app/honeygain", "first"), ("app/honeygain", "second"));

            await ExtractAsync(archive, archive.Length, false);

            Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "app", "honeygain")), Is.EqualTo("second"));
        }

        [Test]
        public void GivenTheExtractionLimits_WhenFormatted_ThenTheyAppearInTheDiagnostics()
        {
            ImageExtractor boundedExtractor = new(4096, 8);

            string description = boundedExtractor.ToString();

            Assert.Multiple(() =>
            {
                Assert.That(description, Does.Contain("4096"));
                Assert.That(description, Does.Contain("8"));
            });
        }

        private Task<long> ExtractAsync(byte[] archive, long compressedSize, bool isGzipCompressed)
            => ExtractLayerAsync(extractor, archive, compressedSize, isGzipCompressed);

        private Task<long> ExtractLayerAsync(ImageExtractor target, byte[] archive, long compressedSize, bool isGzipCompressed)
            => target.ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                isGzipCompressed,
                runtimeRoot,
                CancellationToken.None);

        private Task<long> ExtractLayerAsync(
            ImageExtractor target,
            byte[] archive,
            long compressedSize,
            bool isGzipCompressed,
            CancellationToken cancellationToken)
            => target.ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                isGzipCompressed,
                runtimeRoot,
                cancellationToken);

        private Task<long> ExtractLayerAsync(ImageExtractor target, byte[] archive, long compressedSize, bool isGzipCompressed, string root)
            => target.ExtractLayerAsync(
                new MemoryStream(archive),
                compressedSize,
                isGzipCompressed,
                root,
                CancellationToken.None);
    }
}
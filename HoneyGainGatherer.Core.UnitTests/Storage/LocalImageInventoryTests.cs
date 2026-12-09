using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the inventory of the locally stored images.
    /// </summary>
    [TestFixture]
    public sealed class LocalImageInventoryTests
    {
        private const string Digest = "014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string OtherDigest = "fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";
        private const string Label = "linux-arm64-014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";

        private string baseDirectory = string.Empty;

        [SetUp]
        public void SetUp()
            => baseDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(baseDirectory))
            {
                Directory.Delete(baseDirectory, true);
            }
        }

        [Test]
        public void GivenNoStoredImages_WhenResolvingTheEffectiveImage_ThenNullIsReturned()
        {
            LocalImageInventory inventory = new(new GathererPaths(baseDirectory));

            Assert.That(inventory.GetEffectiveImage(), Is.Null);
        }

        [Test]
        public void GivenAnActiveImage_WhenResolvingTheEffectiveImage_ThenTheActiveImageIsReturned()
        {
            GathererPaths paths = new(baseDirectory);
            string activeDirectory = paths.GetImageDirectory("linux-arm64", Digest);
            string otherDirectory = paths.GetImageDirectory("linux-arm64", OtherDigest);

            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(activeDirectory));
            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(otherDirectory));
            Directory.CreateDirectory(paths.ImagesDirectory);
            File.WriteAllText(paths.CurrentImagePointerPath, activeDirectory);

            LocalImageInventory inventory = new(paths);

            Assert.That(inventory.GetEffectiveImage()?.Label, Is.EqualTo(Label));
        }

        [Test]
        public void GivenCompleteImagesWithoutAPointer_WhenResolvingTheEffectiveImage_ThenTheNewestCompleteImageIsReturned()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, "linux-arm64", Digest);
            CreateCompleteImage(paths, "linux-arm64", OtherDigest);

            LocalImageInventory inventory = new(paths);

            Assert.That(
                inventory.GetEffectiveImage()?.Label,
                Is.EqualTo(string.Concat("linux-arm64-", OtherDigest)));
        }

        [Test]
        public void GivenACompleteAndAnIncompleteImage_WhenResolvingTheEffectiveImage_ThenTheCompleteImageIsPreferred()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, "linux-arm64", Digest);
            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", OtherDigest)));

            LocalImageInventory inventory = new(paths);

            Assert.That(inventory.GetEffectiveImage()?.Label, Is.EqualTo(Label));
        }

        private static void CreateCompleteImage(GathererPaths paths, string platform, string digest)
        {
            string runtimeRoot = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(platform, digest));
            string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllBytes(entrypoint, [1]);
        }

        [Test]
        public void GivenNoImageWasDownloaded_WhenListingTheImages_ThenNothingIsReturned()
        {
            LocalImageInventory inventory = new(new GathererPaths(baseDirectory));

            Assert.That(inventory.GetAll(), Is.Empty);
        }

        [Test]
        public void GivenACompleteImage_WhenListingTheImages_ThenTheImageIsReported()
        {
            GathererPaths paths = new(baseDirectory);
            string runtimeRoot = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", Digest));
            string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllBytes(entrypoint, [1, 2, 3, 4]);

            LocalImageInventory inventory = new(paths);
            List<LocalImage> images = [.. inventory.GetAll()];

            Assert.Multiple(() =>
            {
                Assert.That(images, Has.Count.EqualTo(1));
                Assert.That(images[0].Label, Is.EqualTo(Label));
                Assert.That(images[0].Digest, Is.EqualTo(string.Concat("sha256:", Digest)));
                Assert.That(images[0].IsComplete, Is.True);
                Assert.That(images[0].IsActive, Is.False);
                Assert.That(images[0].SizeInBytes, Is.EqualTo(4));
            });
        }

        [Test]
        public void GivenAnIncompleteImage_WhenListingTheImages_ThenTheImageIsReportedAsIncomplete()
        {
            GathererPaths paths = new(baseDirectory);

            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", Digest)));

            LocalImageInventory inventory = new(paths);

            Assert.That(inventory.GetAll().First().IsComplete, Is.False);
        }

        [Test]
        public void GivenAnActiveImage_WhenListingTheImages_ThenTheImageIsMarkedAsActive()
        {
            GathererPaths paths = new(baseDirectory);
            string imageDirectory = paths.GetImageDirectory("linux-arm64", Digest);

            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(imageDirectory));
            Directory.CreateDirectory(paths.ImagesDirectory);
            File.WriteAllText(paths.CurrentImagePointerPath, imageDirectory);

            LocalImageInventory inventory = new(paths);

            Assert.That(inventory.GetAll().First().IsActive, Is.True);
        }

        [Test]
        public void GivenAStoredImage_WhenRemovingIt_ThenTheImageAndItsExtractedFilesAreDeleted()
        {
            GathererPaths paths = new(baseDirectory);
            string imageDirectory = paths.GetImageDirectory("linux-arm64", Digest);

            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(imageDirectory));

            LocalImageInventory inventory = new(paths);

            Assert.Multiple(() =>
            {
                Assert.That(inventory.Remove(Label), Is.True);
                Assert.That(Directory.Exists(imageDirectory), Is.False);
                Assert.That(inventory.GetAll(), Is.Empty);
            });
        }

        [Test]
        public void GivenAnUnknownImage_WhenRemovingIt_ThenFalseIsReturned()
        {
            LocalImageInventory inventory = new(new GathererPaths(baseDirectory));

            Assert.That(inventory.Remove("linux-arm64-unknown"), Is.False);
        }

        [Test]
        public void GivenTwoImages_WhenRetainingOnlyOne_ThenEveryOtherImageIsRemoved()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, "linux-arm64", Digest);
            CreateCompleteImage(paths, "linux-arm64", OtherDigest);

            LocalImageInventory inventory = new(paths);

            int removed = inventory.RetainOnly(Label);

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.EqualTo(1));
                Assert.That(inventory.GetAll(), Has.Count.EqualTo(1));
                Assert.That(inventory.GetAll().First().Label, Is.EqualTo(Label));
            });
        }

        [Test]
        public void GivenASingleImage_WhenRetainingOnlyIt_ThenNothingIsRemoved()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, "linux-arm64", Digest);

            LocalImageInventory inventory = new(paths);

            Assert.Multiple(() =>
            {
                Assert.That(inventory.RetainOnly(Label), Is.Zero);
                Assert.That(inventory.GetAll(), Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void GivenALabelledImage_WhenDerivingTheDigest_ThenTheDigestPrefixIsRestored()
            => Assert.That(
                LocalImageInventory.DeriveDigest(Label),
                Is.EqualTo(string.Concat("sha256:", Digest)));

    }
}
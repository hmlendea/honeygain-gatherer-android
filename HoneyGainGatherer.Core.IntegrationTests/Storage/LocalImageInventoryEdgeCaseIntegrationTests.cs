using System;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises local image inventory ordering, activity, sizing, and retention edge cases.
    /// </summary>
    [TestFixture]
    public sealed class LocalImageInventoryEdgeCaseIntegrationTests
    {
        private const string OlderDigest = "014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string NewerDigest = "fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

        private TemporaryDirectory directory = null!;
        private GathererPaths paths = null!;
        private LocalImageInventory inventory = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            paths = new GathererPaths(directory.Path);
            paths.EnsureCreated();
            inventory = new LocalImageInventory(paths);
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenTheImagesDirectoryDoesNotExist_WhenListing_ThenTheResultIsEmpty()
        {
            Directory.Delete(paths.ImagesDirectory);

            Assert.That(inventory.GetAll(), Is.Empty);
        }

        [Test]
        public void GivenTwoImages_WhenListing_ThenLabelsAreSortedDescending()
        {
            CreateImage("linux-arm64-a");
            CreateImage("linux-arm64-z");

            Assert.That(inventory.GetAll().Select(image => image.Label), Is.EqualTo(new[] { "linux-arm64-z", "linux-arm64-a" }));
        }

        [Test]
        public void GivenAnImageWithAnEntryPoint_WhenListing_ThenItIsComplete()
        {
            CreateCompleteImage("linux-arm64-a");

            Assert.That(inventory.GetAll().Single().IsComplete, Is.True);
        }

        [Test]
        public void GivenAnImageWithoutAnEntryPoint_WhenListing_ThenItIsIncomplete()
        {
            CreateImage("linux-arm64-a");

            Assert.That(inventory.GetAll().Single().IsComplete, Is.False);
        }

        [Test]
        public void GivenAnActivePointerWithTrailingWhitespace_WhenListing_ThenTheImageIsActive()
        {
            CreateImage("linux-arm64-a");
            string imagePath = Path.Combine(paths.ImagesDirectory, "linux-arm64-a");
            File.WriteAllText(paths.CurrentImagePointerPath, string.Concat(imagePath, "\n"));

            Assert.That(inventory.GetAll().Single().IsActive, Is.True);
        }

        [Test]
        public void GivenAnActivePointerToAParentDirectory_WhenListing_ThenTheMatchingImageIsNotActive()
        {
            CreateImage("linux-arm64-a");
            File.WriteAllText(paths.CurrentImagePointerPath, paths.ImagesDirectory);

            Assert.That(inventory.GetAll().Single().IsActive, Is.False);
        }

        [Test]
        public void GivenAnActiveIncompleteImage_WhenResolving_ThenTheActiveImageWins()
        {
            CreateCompleteImage("linux-arm64-a");
            CreateImage("linux-arm64-z");
            File.WriteAllText(paths.CurrentImagePointerPath, Path.Combine(paths.ImagesDirectory, "linux-arm64-z"));

            Assert.That(inventory.GetEffectiveImage()?.Label, Is.EqualTo("linux-arm64-z"));
        }

        [Test]
        public void GivenNoActiveImageAndSeveralCompleteImages_WhenResolving_ThenTheNewestCompleteImageWins()
        {
            CreateCompleteImage("linux-arm64-a");
            CreateCompleteImage("linux-arm64-z");

            Assert.That(inventory.GetEffectiveImage()?.Label, Is.EqualTo("linux-arm64-z"));
        }

        [Test]
        public void GivenOnlyIncompleteImages_WhenResolving_ThenTheNewestImageWins()
        {
            CreateImage("linux-arm64-a");
            CreateImage("linux-arm64-z");

            Assert.That(inventory.GetEffectiveImage()?.Label, Is.EqualTo("linux-arm64-z"));
        }

        [Test]
        public void GivenAnImageWithNestedFiles_WhenListing_ThenTheNestedBytesAreCounted()
        {
            string root = GathererPaths.GetRuntimeRoot(Path.Combine(paths.ImagesDirectory, "linux-arm64-a"));
            Directory.CreateDirectory(Path.Combine(root, "etc"));
            File.WriteAllBytes(Path.Combine(root, "etc", "issue"), [1, 2, 3, 4]);

            Assert.That(inventory.GetAll().Single().SizeInBytes, Is.EqualTo(4));
        }

        [Test]
        public void GivenAStoredImage_WhenRemoving_ThenEveryNestedFileIsDeleted()
        {
            CreateCompleteImage("linux-arm64-a");
            string imagePath = Path.Combine(paths.ImagesDirectory, "linux-arm64-a");

            bool removed = inventory.Remove("linux-arm64-a");

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.True);
                Assert.That(Directory.Exists(imagePath), Is.False);
                Assert.That(inventory.GetAll(), Is.Empty);
            });
        }

        [Test]
        public void GivenAnInactiveImage_WhenRemoving_ThenThePointerIsRetained()
        {
            CreateImage("linux-arm64-a");
            CreateImage("linux-arm64-z");
            string activePath = Path.Combine(paths.ImagesDirectory, "linux-arm64-z");
            File.WriteAllText(paths.CurrentImagePointerPath, activePath);

            bool removed = inventory.Remove("linux-arm64-a");

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.True);
                Assert.That(File.ReadAllText(paths.CurrentImagePointerPath), Is.EqualTo(activePath));
            });
        }

        [Test]
        public void GivenOnlyTheRetainedImage_WhenRetainingOnly_ThenZeroImagesAreRemoved()
        {
            CreateImage("linux-arm64-a");

            Assert.That(inventory.RetainOnly("linux-arm64-a"), Is.Zero);
        }

        [Test]
        public void GivenAnUnknownRetainedLabel_WhenRetainingOnly_ThenEveryExistingImageIsRemoved()
        {
            CreateImage("linux-arm64-a");
            CreateImage("linux-arm64-z");

            int removed = inventory.RetainOnly("linux-arm64-unknown");

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.EqualTo(2));
                Assert.That(inventory.GetAll(), Is.Empty);
            });
        }

        [Test]
        public void GivenALabelWithSeveralSeparators_WhenDerivingTheDigest_ThenOnlyTheLastSeparatorIsSignificant()
            => Assert.That(
                LocalImageInventory.DeriveDigest("linux-arm64-build-abcdef"),
                Is.EqualTo("sha256:abcdef"));

        [Test]
        public void GivenALabelEndingWithASeparator_WhenDerivingTheDigest_ThenTheLabelIsReturned()
            => Assert.That(
                LocalImageInventory.DeriveDigest("linux-arm64-"),
                Is.EqualTo("linux-arm64-"));

        [Test]
        public void GivenAFileThatLooksLikeAnImageDirectory_WhenListing_ThenTheFileIsIgnored()
        {
            File.WriteAllText(Path.Combine(paths.ImagesDirectory, "linux-arm64-a"), "not a directory");

            Assert.That(inventory.GetAll(), Is.Empty);
        }

        private void CreateImage(string label)
            => Directory.CreateDirectory(Path.Combine(paths.ImagesDirectory, label, "rootfs"));

        private void CreateCompleteImage(string label)
        {
            string entrypoint = Path.Combine(paths.ImagesDirectory, label, "rootfs", "app", "honeygain");
            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");
        }
    }
}
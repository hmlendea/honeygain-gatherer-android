using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Storage
{
    /// <summary>
    /// Exercises the local image inventory and the real extraction pipeline together.
    /// </summary>
    [TestFixture]
    public sealed class LocalImageInventoryIntegrationTests
    {
        private const string Digest = "014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048";
        private const string OtherDigest = "fe340e0539532ba79635cb359291d9491aae38c3edb7b0bb5b0a7e22e671fe0a";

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
        public void GivenNoImages_WhenListing_ThenNothingIsReturnedAndTheEffectiveImageIsNull()
        {
            Assert.Multiple(() =>
            {
                Assert.That(inventory.GetAll(), Is.Empty);
                Assert.That(inventory.GetEffectiveImage(), Is.Null);
            });
        }

        [Test]
        public void GivenACorruptPointer_WhenResolvingTheEffectiveImage_ThenTheNewestCompleteImageIsReturned()
        {
            CreateCompleteImage(Digest);
            File.WriteAllText(paths.CurrentImagePointerPath, "not-a-real-directory");

            LocalImage? image = inventory.GetEffectiveImage();

            Assert.Multiple(() =>
            {
                Assert.That(image, Is.Not.Null);
                Assert.That(image!.IsActive, Is.False);
                Assert.That(image.Digest, Is.EqualTo(string.Concat("sha256:", Digest)));
            });
        }

        [Test]
        public void GivenAWhitespaceOnlyPointer_WhenResolvingTheEffectiveImage_ThenTheCompleteImageIsReturned()
        {
            CreateCompleteImage(Digest);
            File.WriteAllText(paths.CurrentImagePointerPath, "   ");

            Assert.That(inventory.GetEffectiveImage()?.IsComplete, Is.True);
        }

        [Test]
        public void GivenAnActiveImage_WhenResolvingTheEffectiveImage_ThenThePointerSelectsIt()
        {
            CreateCompleteImage(Digest);
            CreateCompleteImage(OtherDigest);
            string activeDirectory = paths.GetImageDirectory("linux-arm64", OtherDigest);
            File.WriteAllText(paths.CurrentImagePointerPath, string.Concat(activeDirectory, Environment.NewLine));

            Assert.That(
                inventory.GetEffectiveImage()?.Digest,
                Is.EqualTo(string.Concat("sha256:", OtherDigest)));
        }

        [Test]
        public void GivenAnIncompleteImage_WhenListing_ThenItIsReportedAsIncomplete()
        {
            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", Digest)));

            LocalImage image = inventory.GetAll().First();

            Assert.Multiple(() =>
            {
                Assert.That(image.IsComplete, Is.False);
                Assert.That(image.SizeInBytes, Is.Zero);
            });
        }

        [Test]
        public void GivenAStrayLeafDirectory_WhenListing_ThenItIsReportedAsAnImage()
        {
            string strayDirectory = Path.Combine(paths.ImagesDirectory, "stray");
            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(strayDirectory));

            Assert.That(inventory.GetAll().Any(image => image.Label == "stray"), Is.True);
        }

        [Test]
        public void GivenADigestPrefixedDirectory_WhenListing_ThenItIsSkipped()
        {
            CreateDirectory(string.Concat("sha256:", Digest));

            Assert.That(inventory.GetAll(), Is.Empty);
        }

        [Test]
        public void GivenANestedEntryPoint_WhenListing_ThenTheImageIsComplete()
        {
            CreateCompleteImage(Digest);

            Assert.That(inventory.GetAll().Single().IsComplete, Is.True);
        }

        [Test]
        public void GivenHiddenFiles_WhenListing_ThenTheirBytesCountTowardsTheSize()
        {
            string imageDirectory = paths.GetImageDirectory("linux-arm64", Digest);
            string runtimeRoot = GathererPaths.GetRuntimeRoot(imageDirectory);
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "app"));
            File.WriteAllBytes(Path.Combine(runtimeRoot, "app", "honeygain"), [1, 2, 3]);
            File.WriteAllBytes(Path.Combine(runtimeRoot, ".hidden"), [1, 2]);

            Assert.That(inventory.GetAll().Single().SizeInBytes, Is.EqualTo(5));
        }

        [Test]
        public void GivenAnActiveImage_WhenRemovingIt_ThenThePointerFileIsRemovedToo()
        {
            CreateCompleteImage(Digest);
            string activeDirectory = paths.GetImageDirectory("linux-arm64", Digest);
            File.WriteAllText(paths.CurrentImagePointerPath, activeDirectory);

            bool removed = inventory.Remove(Path.GetFileName(activeDirectory));

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.True);
                Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.False);
            });
        }

        [Test]
        public void GivenAnUnknownImage_WhenRemoving_ThenNothingIsDeleted()
        {
            CreateCompleteImage(Digest);

            Assert.That(inventory.Remove("linux-arm64-unknown"), Is.False);
        }

        [Test]
        public void GivenSupersededImages_WhenRetainingOnlyTheLast_ThenOnlyTheLastSurvives()
        {
            CreateCompleteImage(Digest);
            CreateCompleteImage(OtherDigest);

            string label = string.Concat("linux-arm64-", Digest);
            int removed = inventory.RetainOnly(label);

            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.EqualTo(1));
                Assert.That(inventory.GetAll().Select(image => image.Label), Is.EqualTo(new[] { label }));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyLabel_WhenRetaining_ThenAnArgumentExceptionIsThrown(string label)
            => Assert.That(
                () => inventory.RetainOnly(label),
                Throws.ArgumentException);

        [TestCase("")]
        [TestCase("   ")]
        public void GivenAnEmptyLabel_WhenRemoving_ThenAnArgumentExceptionIsThrown(string label)
            => Assert.That(
                () => inventory.Remove(label),
                Throws.ArgumentException);

        [Test]
        public void GivenAbsentPaths_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new LocalImageInventory(null!),
                Throws.ArgumentNullException);

        [TestCase("linux-arm64-abcdef", "sha256:abcdef")]
        [TestCase("abcdef", "abcdef")]
        [TestCase("linux-arm64-", "linux-arm64-")]
        [TestCase("linux-", "linux-")]
        public void GivenALabel_WhenDerivingTheDigest_ThenTheExpectedDigestResults(string label, string expected)
            => Assert.That(LocalImageInventory.DeriveDigest(label), Is.EqualTo(expected));

        private void CreateCompleteImage(string digest)
        {
            string runtimeRoot = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", digest));
            string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");
        }

        private string CreateDirectory(string name)
        {
            string directoryPath = Path.Combine(paths.ImagesDirectory, name);
            Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(directoryPath));

            return directoryPath;
        }
    }
}
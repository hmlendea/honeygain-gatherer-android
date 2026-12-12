using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the boundaries of the local-image inventory.
    /// </summary>
    [TestFixture]
    public sealed class LocalImageInventoryEdgeCaseTests
    {
        private const string FirstDigest = "aaaa00000000000000000000000000000000000000000000000000000000000000";
        private const string SecondDigest = "bbbb00000000000000000000000000000000000000000000000000000000000000";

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
        public void GivenTwoImages_WhenListingThem_ThenTheyAreOrderedFromNewestToOldest()
        {
            GathererPaths paths = new(baseDirectory);

            CreateIncompleteImage(paths, FirstDigest);
            CreateIncompleteImage(paths, SecondDigest);

            List<LocalImage> images = [.. new LocalImageInventory(paths).GetAll()];

            Assert.Multiple(() =>
            {
                Assert.That(images, Has.Count.EqualTo(2));
                Assert.That(images[0].Label, Is.EqualTo(string.Concat("linux-arm64-", SecondDigest)));
                Assert.That(images[1].Label, Is.EqualTo(string.Concat("linux-arm64-", FirstDigest)));
            });
        }

        [Test]
        public void GivenACompleteImageWithNestedFiles_WhenListingIt_ThenTheSizeSumsEveryFile()
        {
            GathererPaths paths = new(baseDirectory);
            string imageDirectory = paths.GetImageDirectory("linux-arm64", FirstDigest);

            CreateCompleteImage(paths, FirstDigest, 4);
            File.WriteAllBytes(Path.Combine(imageDirectory, "extra.bin"), new byte[6]);

            LocalImage image = new LocalImageInventory(paths).GetAll().Single();

            Assert.That(image.SizeInBytes, Is.EqualTo(10));
        }

        [Test]
        public void GivenAnActiveImage_WhenRemovingIt_ThenThePointerFileIsDeleted()
        {
            GathererPaths paths = new(baseDirectory);
            string imageDirectory = paths.GetImageDirectory("linux-arm64", FirstDigest);

            CreateCompleteImage(paths, FirstDigest, 4);
            File.WriteAllText(paths.CurrentImagePointerPath, imageDirectory);

            LocalImageInventory inventory = new(paths);

            Assert.Multiple(() =>
            {
                Assert.That(inventory.Remove(string.Concat("linux-arm64-", FirstDigest)), Is.True);
                Assert.That(File.Exists(paths.CurrentImagePointerPath), Is.False);
            });
        }

        [Test]
        public void GivenAPointerToAnAbsentImage_WhenResolvingTheEffectiveImage_ThenTheNewestCompleteImageIsUsed()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, FirstDigest, 4);
            File.WriteAllText(
                paths.CurrentImagePointerPath,
                paths.GetImageDirectory("linux-arm64", SecondDigest));

            LocalImage? image = new LocalImageInventory(paths).GetEffectiveImage();

            Assert.That(image?.Label, Is.EqualTo(string.Concat("linux-arm64-", FirstDigest)));
        }

        [Test]
        public void GivenOnlyIncompleteImages_WhenResolvingTheEffectiveImage_ThenTheNewestImageIsUsed()
        {
            GathererPaths paths = new(baseDirectory);

            CreateIncompleteImage(paths, FirstDigest);
            CreateIncompleteImage(paths, SecondDigest);

            LocalImage? image = new LocalImageInventory(paths).GetEffectiveImage();

            Assert.Multiple(() =>
            {
                Assert.That(image?.Label, Is.EqualTo(string.Concat("linux-arm64-", SecondDigest)));
                Assert.That(image?.IsComplete, Is.False);
            });
        }

        [TestCase("linux-arm64-")]
        [TestCase("plainlabel")]
        public void GivenALabelWithoutADerivableDigest_WhenDerivingTheDigest_ThenTheLabelIsReturned(string label)
            => Assert.That(LocalImageInventory.DeriveDigest(label), Is.EqualTo(label));

        [Test]
        public void GivenALabelWithATrailingSeparator_WhenDerivingTheDigest_ThenTheLabelIsReturned()
            => Assert.That(
                LocalImageInventory.DeriveDigest("linux-arm64-"),
                Is.EqualTo("linux-arm64-"));

        [Test]
        public void GivenALabelWithAnInnerSeparator_WhenDerivingTheDigest_ThenOnlyTheLastSegmentIsKept()
            => Assert.That(
                LocalImageInventory.DeriveDigest("linux-arm64"),
                Is.EqualTo("sha256:arm64"));

        [Test]
        public void GivenACompleteImage_WhenRemovingAnUnrelatedLabel_ThenItRemains()
        {
            GathererPaths paths = new(baseDirectory);

            CreateCompleteImage(paths, FirstDigest, 4);

            LocalImageInventory inventory = new(paths);

            Assert.Multiple(() =>
            {
                Assert.That(inventory.Remove(string.Concat("linux-arm64-", SecondDigest)), Is.False);
                Assert.That(inventory.GetAll(), Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void GivenMissingLabels_WhenRemovingOrRetaining_ThenArgumentsAreValidated()
        {
            LocalImageInventory inventory = new(new GathererPaths(baseDirectory));

            Assert.Multiple(() =>
            {
                Assert.That(() => inventory.Remove(" "), Throws.InstanceOf<ArgumentException>());
                Assert.That(() => inventory.RetainOnly(null!), Throws.InstanceOf<ArgumentException>());
                Assert.That(() => LocalImageInventory.DeriveDigest(""), Throws.InstanceOf<ArgumentException>());
            });
        }

        [Test]
        public void GivenMissingPaths_WhenConstructingAnInventory_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new LocalImageInventory(null!),
                Throws.ArgumentNullException);

        private static void CreateCompleteImage(GathererPaths paths, string digest, int size)
            => CreateCompleteImage(paths, digest, size, "linux-arm64");

        private static void CreateCompleteImage(GathererPaths paths, string digest, int size, string platform)
        {
            string runtimeRoot = GathererPaths.GetRuntimeRoot(paths.GetImageDirectory(platform, digest));
            string entrypoint = Path.Combine(runtimeRoot, "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllBytes(entrypoint, new byte[size]);
        }

        private static void CreateIncompleteImage(GathererPaths paths, string digest)
            => Directory.CreateDirectory(GathererPaths.GetRuntimeRoot(paths.GetImageDirectory("linux-arm64", digest)));
    }
}

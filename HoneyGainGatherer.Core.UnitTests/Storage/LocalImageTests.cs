using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the value semantics of a local image description.
    /// </summary>
    [TestFixture]
    public sealed class LocalImageTests
    {
        [Test]
        public void GivenALocalImage_WhenInspecting_ThenEveryConstructorValueIsRetained()
        {
            LocalImage image = new("linux-arm64-abc", "sha256:abc", true, false, 613);

            Assert.Multiple(() =>
            {
                Assert.That(image.Label, Is.EqualTo("linux-arm64-abc"));
                Assert.That(image.Digest, Is.EqualTo("sha256:abc"));
                Assert.That(image.IsComplete, Is.True);
                Assert.That(image.IsActive, Is.False);
                Assert.That(image.SizeInBytes, Is.EqualTo(613));
            });
        }

        [Test]
        public void GivenTwoLocalImagesWithTheSameValues_WhenComparing_ThenTheyAreEqual()
        {
            LocalImage first = new("linux-arm64-abc", "sha256:abc", true, false, 613);
            LocalImage second = new("linux-arm64-abc", "sha256:abc", true, false, 613);

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void GivenTwoLocalImagesWithDifferentActivity_WhenComparing_ThenTheyAreNotEqual()
        {
            LocalImage first = new("linux-arm64-abc", "sha256:abc", true, false, 613);
            LocalImage second = new("linux-arm64-abc", "sha256:abc", true, true, 613);

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void GivenALocalImage_WhenConvertingToItsString_ThenTheLabelIsIncluded()
        {
            LocalImage image = new("linux-arm64-abc", "sha256:abc", true, false, 613);

            Assert.That(image.ToString(), Does.Contain("linux-arm64-abc"));
        }
    }
}

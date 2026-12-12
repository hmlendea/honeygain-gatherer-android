using System;
using System.IO;

using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies argument validation and naming boundaries for gatherer paths.
    /// </summary>
    [TestFixture]
    public sealed class GathererPathsEdgeCaseTests
    {
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void GivenAMissingBaseDirectory_WhenConstructingPaths_ThenAnArgumentExceptionIsThrown(
            string? baseDirectory)
            => Assert.That(
                () => new GathererPaths(baseDirectory!),
                Throws.InstanceOf<ArgumentException>());

        [Test]
        public void GivenAPath_WhenReadingItsDirectories_ThenTheExpectedSubdirectoriesAreUsed()
        {
            GathererPaths paths = new(Path.Combine("root", "app"));

            Assert.Multiple(() =>
            {
                Assert.That(paths.ImagesDirectory, Does.EndWith(Path.Combine("app", "images")));
                Assert.That(paths.LogsDirectory, Does.EndWith(Path.Combine("app", "logs")));
                Assert.That(paths.CurrentImagePointerPath, Does.EndWith(Path.Combine("app", "images", "current-image")));
            });
        }

        [Test]
        public void GivenAPlatformAndDigestWithoutTheShaPrefix_WhenCreatingAName_ThenTheDigestIsRetained()
            => Assert.That(
                GathererPaths.CreateImageDirectoryName("linux-arm64", "abcdef"),
                Is.EqualTo("linux-arm64-abcdef"));

        [Test]
        public void GivenAPlatformAndDigestWithMultipleShaPrefixes_WhenCreatingAName_ThenEveryPrefixIsRemoved()
            => Assert.That(
                GathererPaths.CreateImageDirectoryName("linux-arm64", "sha256:sha256:abc"),
                Is.EqualTo("linux-arm64-abc"));

        [Test]
        public void GivenAMissingPlatform_WhenCreatingAnImageDirectory_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new GathererPaths("root").GetImageDirectory(" ", "sha256:abc"),
                Throws.ArgumentException);

        [Test]
        public void GivenAMissingDigest_WhenCreatingAnImageDirectory_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new GathererPaths("root").GetImageDirectory("linux-arm64", ""),
                Throws.ArgumentException);

        [Test]
        public void GivenAMissingImageDirectory_WhenResolvingTheRuntimeRoot_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => GathererPaths.GetRuntimeRoot(null!),
                Throws.InstanceOf<ArgumentException>());
    }
}

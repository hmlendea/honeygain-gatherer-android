using System;
using System.IO;

using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Storage
{
    /// <summary>
    /// Verifies the directory layout of the gatherer.
    /// </summary>
    [TestFixture]
    public sealed class GathererPathsTests
    {
        [Test]
        public void GetImageDirectory_UsesThePlatformAndTheDigest()
        {
            GathererPaths paths = new("/data/app");

            string directory = paths.GetImageDirectory(
                "linux-arm64",
                "sha256:014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048");

            Assert.That(
                directory,
                Is.EqualTo(
                    "/data/app/images/linux-arm64-014007779ecbf0be11432dbe2f931257825ab0f00e1c42955c005e939c30d048"));
        }

        [Test]
        public void CreateImageDirectoryName_ReplacesTheDigestPrefix()
            => Assert.That(
                GathererPaths.CreateImageDirectoryName("linux-amd64", "sha256:abcdef"),
                Is.EqualTo("linux-amd64-abcdef"));

        [Test]
        public void GetRuntimeRoot_PlacesTheRootInsideTheImageDirectory()
            => Assert.That(
                GathererPaths.GetRuntimeRoot("/data/app/images/linux-arm64-abc"),
                Is.EqualTo(Path.Combine("/data/app/images/linux-arm64-abc", "rootfs")));

        [Test]
        public void EnsureCreated_CreatesTheImagesAndLogsDirectories()
        {
            string baseDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

            try
            {
                GathererPaths paths = new(baseDirectory);

                paths.EnsureCreated();

                Assert.Multiple(() =>
                {
                    Assert.That(Directory.Exists(paths.ImagesDirectory), Is.True);
                    Assert.That(Directory.Exists(paths.LogsDirectory), Is.True);
                });
            }
            finally
            {
                if (Directory.Exists(baseDirectory))
                {
                    Directory.Delete(baseDirectory, true);
                }
            }
        }
    }
}
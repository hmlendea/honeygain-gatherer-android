using HoneyGainGatherer.Core.Processes;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Processes
{
    /// <summary>
    /// Verifies the mutable collections of a process launch request.
    /// </summary>
    [TestFixture]
    public sealed class ProcessLaunchRequestTests
    {
        [Test]
        public void GivenAFreshRequest_WhenInspecting_ThenEveryFieldIsEmpty()
        {
            ProcessLaunchRequest request = new();

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.Empty);
                Assert.That(request.WorkingDirectory, Is.Empty);
                Assert.That(request.Arguments, Is.Empty);
                Assert.That(request.EnvironmentVariables, Is.Empty);
            });
        }

        [Test]
        public void GivenARequest_WhenPopulatingIt_ThenTheValuesAreRetainedInOrder()
        {
            ProcessLaunchRequest request = new()
            {
                ExecutablePath = "/lib/libproot.so",
                WorkingDirectory = "/lib"
            };

            request.Arguments.Add("--rootfs=/rootfs");
            request.Arguments.Add("--cwd=/app");
            request.EnvironmentVariables["PROOT_TMP_DIR"] = "/cache";

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.EqualTo("/lib/libproot.so"));
                Assert.That(request.WorkingDirectory, Is.EqualTo("/lib"));
                Assert.That(request.Arguments, Is.EqualTo(new[] { "--rootfs=/rootfs", "--cwd=/app" }));
                Assert.That(request.EnvironmentVariables["PROOT_TMP_DIR"], Is.EqualTo("/cache"));
            });
        }

        [Test]
        public void GivenTwoRequests_WhenModifyingTheFirst_ThenTheSecondIsUnaffected()
        {
            ProcessLaunchRequest first = new();
            ProcessLaunchRequest second = new();

            first.Arguments.Add("--link2symlink");
            first.EnvironmentVariables["PROOT_LOADER"] = "/lib/libproot-loader.so";

            Assert.Multiple(() =>
            {
                Assert.That(second.Arguments, Is.Empty);
                Assert.That(second.EnvironmentVariables, Is.Empty);
            });
        }
    }
}

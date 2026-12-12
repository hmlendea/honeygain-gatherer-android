using System.Collections.Generic;
using System.IO;

using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the process request assembled by the proot runtime executor.
    /// </summary>
    [TestFixture]
    public sealed class ProotRuntimeExecutorTests
    {
        private string runtimeRoot = string.Empty;
        private string temporaryDirectory = string.Empty;

        [SetUp]
        public void SetUp()
        {
            runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "rootfs");
            temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));
        }

        [TearDown]
        public void TearDown()
        {
            string runtimeDirectory = Directory.GetParent(runtimeRoot)!.FullName;

            if (Directory.Exists(runtimeDirectory))
            {
                Directory.Delete(runtimeDirectory, true);
            }

            if (Directory.Exists(temporaryDirectory))
            {
                Directory.Delete(temporaryDirectory, true);
            }
        }

        [Test]
        public void GivenAValidPlan_WhenStartingTheExecutor_ThenTheProotRequestContainsThePlanAndRuntimeEnvironment()
        {
            StubLaunchedProcess process = new();
            RecordingProcessLauncher launcher = new(process);
            ProotRuntimeExecutor executor = CreateExecutor(launcher);
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = runtimeRoot
            };
            plan.Arguments.Add("-device");
            plan.Arguments.Add("honey-gain-box");
            plan.EnvironmentVariables["EMAIL"] = "elodia@example.com";

            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(execution, Is.Not.Null);
                Assert.That(request.ExecutablePath, Is.EqualTo("/native/libproot.so"));
                Assert.That(request.WorkingDirectory, Is.EqualTo("/native"));
                Assert.That(request.EnvironmentVariables["EMAIL"], Is.EqualTo("elodia@example.com"));
                Assert.That(request.EnvironmentVariables["PROOT_LOADER"], Is.EqualTo("/native/libproot-loader.so"));
                Assert.That(request.EnvironmentVariables["PROOT_TMP_DIR"], Is.EqualTo(temporaryDirectory));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Is.EqualTo("/native"));
                Assert.That(request.Arguments[^1], Is.EqualTo("honey-gain-box"));
                Assert.That(File.ReadAllText(Path.Combine(runtimeRoot, "etc", "resolv.conf")), Does.Contain("nameserver 192.0.2.1"));
                Assert.That(Directory.Exists(temporaryDirectory), Is.True);
            });
        }

        [Test]
        public void GivenAProotPathWithoutADirectory_WhenStartingTheExecutor_ThenTheWorkingDirectoryIsBlank()
        {
            StubLaunchedProcess process = new();
            RecordingProcessLauncher launcher = new(process);
            ProotRuntimeExecutor executor = new(
                launcher,
                new RecordingGathererLog(),
                "proot",
                "loader",
                temporaryDirectory,
                ["192.0.2.1"]);
            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };

            executor.Start(plan);

            Assert.That(launcher.LastRequest!.WorkingDirectory, Is.Empty);
        }

        [Test]
        public void GivenAPlanWithSeveralEnvironmentVariables_WhenStartingTheExecutor_ThenAllVariablesAreCopied()
        {
            StubLaunchedProcess process = new();
            RecordingProcessLauncher launcher = new(process);
            ProotRuntimeExecutor executor = CreateExecutor(launcher);
            RuntimeLaunchPlan plan = new() { RuntimeRoot = runtimeRoot };
            plan.EnvironmentVariables["EMAIL"] = "elodia@example.com";
            plan.EnvironmentVariables["PASSWORD"] = "P@ssw0rd!";
            plan.EnvironmentVariables["DEVICE_NAME"] = "honey-gain-box";

            executor.Start(plan);

            Assert.Multiple(() =>
            {
                Assert.That(launcher.LastRequest!.EnvironmentVariables["EMAIL"], Is.EqualTo("elodia@example.com"));
                Assert.That(launcher.LastRequest.EnvironmentVariables["PASSWORD"], Is.EqualTo("P@ssw0rd!"));
                Assert.That(launcher.LastRequest.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenAPlan_WhenStartingTheExecutor_ThenTheDescriptionIdentifiesProot()
        {
            ProotRuntimeExecutor executor = CreateExecutor(new RecordingProcessLauncher(new StubLaunchedProcess()));

            Assert.That(executor.Description, Does.Contain("proot"));
        }

        [Test]
        public void GivenAMissingPlan_WhenStartingTheExecutor_ThenAnArgumentNullExceptionIsThrown()
        {
            ProotRuntimeExecutor executor = CreateExecutor(new RecordingProcessLauncher(new StubLaunchedProcess()));

            Assert.That(() => executor.Start(null!), Throws.ArgumentNullException);
        }

        private ProotRuntimeExecutor CreateExecutor(RecordingProcessLauncher launcher)
            => new(
                launcher,
                new RecordingGathererLog(),
                "/native/libproot.so",
                "/native/libproot-loader.so",
                temporaryDirectory,
                new List<string> { "192.0.2.1", "198.51.100.1" });
    }
}

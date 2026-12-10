using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises the runtime plan and proot process-launch boundary.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;
        private RecordingGathererLog log = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            log = new RecordingGathererLog();
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnExtractedEntrypoint_WhenBuildingThePlan_ThenThePlanUsesTheRuntimeRoot()
        {
            string imageDirectory = CreateImageDirectory();

            RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(imageDirectory);

            Assert.Multiple(() =>
            {
                Assert.That(plan.RuntimeRoot, Is.EqualTo(GathererPaths.GetRuntimeRoot(imageDirectory)));
                Assert.That(plan.Arguments, Is.Empty);
                Assert.That(plan.EnvironmentVariables, Is.Empty);
            });
        }

        [Test]
        public void GivenAnImageWithoutAnEntrypoint_WhenBuildingThePlan_ThenAnInvalidOperationExceptionIsThrown()
        {
            string imageDirectory = directory.Combine("missing");
            Directory.CreateDirectory(imageDirectory);

            Assert.That(
                () => RuntimePlanBuilder.Build(imageDirectory),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenCredentials_WhenApplyingThem_ThenArgumentsAndEnvironmentVariablesAreConsistent()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Is.EqualTo([
                    "-tou-accept",
                    "-email",
                    "test@example.com",
                    "-pass",
                    "Parola123!",
                    "-device",
                    "honey-gain-box"]));
                Assert.That(plan.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(plan.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenAPlanWithArguments_WhenBuildingProotArguments_ThenTheRootAndBindingsArePresent()
        {
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            List<string> arguments = new(RuntimePlanBuilder.BuildProotArguments(plan));

            Assert.Multiple(() =>
            {
                Assert.That(arguments[0], Is.EqualTo(string.Concat("--rootfs=", plan.RuntimeRoot)));
                Assert.That(arguments, Does.Contain("--cwd=/app"));
                Assert.That(arguments, Does.Contain("--kill-on-exit"));
                Assert.That(arguments, Does.Contain("--link2symlink"));
                Assert.That(arguments, Does.Contain("--bind=/dev:/dev"));
                Assert.That(arguments, Does.Contain("--bind=/proc:/proc"));
                Assert.That(arguments, Does.Contain("--bind=/sys:/sys"));
                Assert.That(arguments[^1], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenAPlanWithoutAnEtcDirectory_WhenWritingResolverConfig_ThenNoFileIsCreated()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(root);

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1"]);

            Assert.That(File.Exists(Path.Combine(root, "etc", "resolv.conf")), Is.False);
        }

        [Test]
        public void GivenNameServers_WhenWritingResolverConfig_ThenTheFileContainsEveryServer()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(root, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1", "198.51.100.1"]);

            string content = File.ReadAllText(Path.Combine(root, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("nameserver 192.0.2.1"));
                Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
                Assert.That(content, Does.EndWith(Environment.NewLine));
            });
        }

        [Test]
        public void GivenAProotExecutor_WhenStarting_ThenTheProcessRequestContainsTheRuntimeEnvironment()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            ProotRuntimeExecutor executor = new(
                launcher,
                log,
                directory.Combine("native", "proot"),
                directory.Combine("native", "loader"),
                directory.Combine("tmp"),
                ["192.0.2.1"]);
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Does.EndWith("proot"));
                Assert.That(request.EnvironmentVariables["PROOT_LOADER"], Does.EndWith("loader"));
                Assert.That(request.EnvironmentVariables["PROOT_TMP_DIR"], Does.EndWith("tmp"));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Does.EndWith(Path.Combine("native")));
                Assert.That(request.Arguments, Does.Contain(string.Concat("--rootfs=", plan.RuntimeRoot)));
                Assert.That(execution.IsRunning, Is.True);
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAProotProcessOutputLine_WhenProduced_ThenTheLineIsLogged()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            ProotRuntimeExecutor executor = new(
                launcher,
                log,
                directory.Combine("proot"),
                directory.Combine("loader"),
                directory.Combine("tmp"),
                ["192.0.2.1"]);
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));

            IRuntimeExecution execution = executor.Start(plan);
            launcher.LastProcess!.EmitOutput("runtime output");

            Assert.That(log.Entries.Any(entry => entry.Message == "runtime output"), Is.True);
            execution.Dispose();
        }

        [Test]
        public void GivenAProcessThatTerminatesDuringStartup_WhenWaiting_ThenTheTerminationIsReported()
        {
            RecordingProcessLauncher launcher = new(true, 613);
            RecordingLaunchedProcess process = (RecordingLaunchedProcess)launcher.Start(new ProcessLaunchRequest());

            bool terminated = process.WaitForTermination(TimeSpan.FromSeconds(20));

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.True);
                Assert.That(process.LastTimeout, Is.EqualTo(TimeSpan.FromSeconds(20)));
            });
        }

        [Test]
        public void GivenAProcessThatDoesNotTerminateDuringStartup_WhenWaiting_ThenFalseIsReturned()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            RecordingLaunchedProcess process = (RecordingLaunchedProcess)launcher.Start(new ProcessLaunchRequest());

            Assert.That(process.WaitForTermination(TimeSpan.FromMilliseconds(1)), Is.False);
        }

        [Test]
        public void GivenAnExecution_WhenStopped_ThenTheProcessReceivesTerminationAndDisposal()
        {
            RecordingProcessLauncher launcher = new(false, 0);
            ProotRuntimeExecutor executor = new(
                launcher,
                log,
                directory.Combine("proot"),
                directory.Combine("loader"),
                directory.Combine("tmp"),
                ["192.0.2.1"]);
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = directory.Combine("rootfs")
            };
            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));

            IRuntimeExecution execution = executor.Start(plan);
            execution.Stop();
            execution.Dispose();

            Assert.Multiple(() =>
            {
                Assert.That(launcher.LastProcess!.IsTerminationRequested, Is.True);
                Assert.That(launcher.LastProcess.IsDisposed, Is.True);
            });
        }

        private string CreateImageDirectory()
        {
            string imageDirectory = directory.Combine("image");
            string entrypoint = Path.Combine(GathererPaths.GetRuntimeRoot(imageDirectory), "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");

            return imageDirectory;
        }
    }
}
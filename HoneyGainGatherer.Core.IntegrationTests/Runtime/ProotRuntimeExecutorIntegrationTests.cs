using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises the proot executor against a recording launcher and the real file system.
    /// </summary>
    [TestFixture]
    public sealed class ProotRuntimeExecutorIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;
        private RecordingGathererLog log = null!;
        private RecordingProcessLauncher launcher = null!;
        private ProotRuntimeExecutor executor = null!;
        private RuntimeLaunchPlan plan = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            log = new RecordingGathererLog();
            launcher = new RecordingProcessLauncher(false, 0);

            executor = new ProotRuntimeExecutor(
                launcher,
                log,
                directory.Combine("native", "libproot.so"),
                directory.Combine("native", "libproot-loader.so"),
                directory.Combine("tmp"),
                ["192.0.2.1", "198.51.100.1"]);

            plan = new RuntimeLaunchPlan
            {
                RuntimeRoot = directory.Combine("rootfs")
            };

            Directory.CreateDirectory(Path.Combine(plan.RuntimeRoot, "etc"));
            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAProotExecutor_WhenStarting_ThenTheExecutableAndWorkingDirectoryTargetTheNativeLibraryDirectory()
        {
            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.ExecutablePath, Is.EqualTo(directory.Combine("native", "libproot.so")));
                Assert.That(request.WorkingDirectory, Is.EqualTo(directory.Combine("native")));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAProotExecutor_WhenStarting_ThenTheLoaderAndTemporaryDirectoryAreForwarded()
        {
            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.EnvironmentVariables["PROOT_LOADER"], Is.EqualTo(directory.Combine("native", "libproot-loader.so")));
                Assert.That(request.EnvironmentVariables["PROOT_TMP_DIR"], Is.EqualTo(directory.Combine("tmp")));
                Assert.That(request.EnvironmentVariables["LD_LIBRARY_PATH"], Is.EqualTo(directory.Combine("native")));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAPlanWithCredentials_WhenStarting_ThenTheEnvironmentVariablesAreForwarded()
        {
            IRuntimeExecution execution = executor.Start(plan);
            ProcessLaunchRequest request = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(request.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(request.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));
                Assert.That(request.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAPlanWithCredentials_WhenStarting_ThenTheArgumentsEndWithTheCredentialArguments()
        {
            IRuntimeExecution execution = executor.Start(plan);
            List<string> arguments = launcher.LastRequest!.Arguments;

            Assert.Multiple(() =>
            {
                Assert.That(arguments[0], Is.EqualTo(string.Concat("--rootfs=", plan.RuntimeRoot)));
                Assert.That(arguments, Does.Contain("--cwd=/app"));
                Assert.That(arguments, Does.Contain("--bind=/dev:/dev"));
                Assert.That(arguments, Does.Contain("--bind=/proc:/proc"));
                Assert.That(arguments, Does.Contain("--bind=/sys:/sys"));
                Assert.That(arguments, Does.Contain("/app/honeygain"));
                Assert.That(arguments[^1], Is.EqualTo("honey-gain-box"));
                Assert.That(arguments, Does.Contain("-tou-accept"));
                Assert.That(arguments, Does.Contain("Parola123!"));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenANameServersList_WhenStarting_ThenTheResolverConfigIsWrittenIntoTheGuestRoot()
        {
            IRuntimeExecution execution = executor.Start(plan);

            string content = File.ReadAllText(Path.Combine(plan.RuntimeRoot, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("nameserver 192.0.2.1"));
                Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAProotExecutor_WhenStarting_ThenTheTemporaryDirectoryIsCreated()
        {
            IRuntimeExecution execution = executor.Start(plan);

            Assert.That(Directory.Exists(directory.Combine("tmp")), Is.True);
            execution.Dispose();
        }

        [Test]
        public void GivenAProotExecutor_WhenStarting_ThenTheStartupIsLogged()
        {
            IRuntimeExecution execution = executor.Start(plan);

            Assert.Multiple(() =>
            {
                Assert.That(log.Entries.Any(entry => entry.Operation.Name == "ImageExecution"), Is.True);
                Assert.That(log.Entries.Any(entry => entry.Message.Contains("proot", StringComparison.OrdinalIgnoreCase)), Is.True);
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAProotExecutor_WhenDescribing_ThenTheDescriptionMentionsAUserSpaceChroot()
        {
            Assert.That(executor.Description, Does.Contain("proot"));
        }

        [Test]
        public void GivenTheLaunchedProcess_WhenStarting_ThenTheReturnedExecutionIsRunning()
        {
            IRuntimeExecution execution = executor.Start(plan);

            Assert.That(execution.IsRunning, Is.True);
            execution.Dispose();
        }

        [Test]
        public void GivenAProotExecutor_WhenStartingTwice_ThenEachStartProducesADistinctRequest()
        {
            IRuntimeExecution first = executor.Start(plan);
            ProcessLaunchRequest firstRequest = launcher.LastRequest!;
            IRuntimeExecution second = executor.Start(plan);
            ProcessLaunchRequest secondRequest = launcher.LastRequest!;

            Assert.Multiple(() =>
            {
                Assert.That(firstRequest, Is.Not.SameAs(secondRequest));
                Assert.That(firstRequest.Arguments, Is.EqualTo(secondRequest.Arguments));
            });

            first.Dispose();
            second.Dispose();
        }

        [Test]
        public void GivenAPlanWithoutCredentials_WhenStarting_ThenNoCredentialArgumentsAreAdded()
        {
            RuntimeLaunchPlan barePlan = new()
            {
                RuntimeRoot = directory.Combine("rootfs-bare")
            };
            Directory.CreateDirectory(Path.Combine(barePlan.RuntimeRoot, "etc"));

            IRuntimeExecution execution = executor.Start(barePlan);
            List<string> arguments = launcher.LastRequest!.Arguments;

            Assert.Multiple(() =>
            {
                Assert.That(arguments, Does.Not.Contain("-email"));
                Assert.That(arguments, Does.Not.Contain("-pass"));
                Assert.That(arguments, Does.Not.Contain("-device"));
                Assert.That(arguments[^1], Is.EqualTo("/app/honeygain"));
            });

            execution.Dispose();
        }

        [Test]
        public void GivenAbsentPlan_WhenStarting_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => executor.Start(null!),
                Throws.ArgumentNullException);

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new ProotRuntimeExecutor(null!, log, "proot", "loader", "tmp", ["192.0.2.1"]),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ProotRuntimeExecutor(launcher, null!, "proot", "loader", "tmp", ["192.0.2.1"]),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new ProotRuntimeExecutor(launcher, log, "  ", "loader", "tmp", ["192.0.2.1"]),
                    Throws.ArgumentException);
                Assert.That(
                    () => new ProotRuntimeExecutor(launcher, log, "proot", "  ", "tmp", ["192.0.2.1"]),
                    Throws.ArgumentException);
                Assert.That(
                    () => new ProotRuntimeExecutor(launcher, log, "proot", "loader", "  ", ["192.0.2.1"]),
                    Throws.ArgumentException);
                Assert.That(
                    () => new ProotRuntimeExecutor(launcher, log, "proot", "loader", "tmp", null!),
                    Throws.ArgumentNullException);
            });
        }

        [Test]
        public void GivenAProotPathWithoutADirectory_WhenStarting_ThenTheLibraryPathOverrideIsEmpty()
        {
            ProotRuntimeExecutor bareExecutor = new(
                launcher,
                log,
                "proot",
                "loader",
                directory.Combine("tmp-2"),
                ["192.0.2.1"]);

            IRuntimeExecution execution = bareExecutor.Start(plan);

            Assert.That(launcher.LastRequest!.EnvironmentVariables["LD_LIBRARY_PATH"], Is.Empty);
            execution.Dispose();
        }
    }
}
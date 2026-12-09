using System;
using System.Collections.Generic;
using System.IO;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the plan that starts the extracted image.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlanBuilderTests
    {
        private static string CreateImageDirectory()
        {
            string imageDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string appDirectory = Path.Combine(imageDirectory, "rootfs", "app");
            string loaderDirectory = Path.Combine(imageDirectory, "rootfs", "lib");

            Directory.CreateDirectory(appDirectory);
            Directory.CreateDirectory(loaderDirectory);
            File.WriteAllText(Path.Combine(appDirectory, "honeygain"), "binary");
            File.WriteAllText(Path.Combine(loaderDirectory, "ld-linux-aarch64.so.1"), "loader");

            return imageDirectory;
        }

        [Test]
        public void GivenAnExtractedImage_WhenBuildingThePlan_ThenThePlanPointsAtTheEntrypoint()
        {
            string imageDirectory = CreateImageDirectory();

            try
            {
                RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(imageDirectory);

                Assert.Multiple(() =>
                {
                    Assert.That(plan.RuntimeRoot, Does.EndWith("rootfs"));
                    Assert.That(plan.Arguments, Is.Empty);
                });
            }
            finally
            {
                Directory.Delete(imageDirectory, true);
            }
        }

        [Test]
        public void GivenAnImageWithoutAnEntrypoint_WhenBuildingThePlan_ThenAnInvalidOperationExceptionIsThrown()
        {
            string missingImageDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

            Assert.That(
                () => RuntimePlanBuilder.Build(missingImageDirectory),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenSettings_WhenApplyingTheCredentials_ThenTheEnvironmentVariablesAreAdded()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(
                plan,
                new GathererSettings
                {
                    DeviceName = "honey-gain-box",
                    OrchestratorApiKey = "Test1234!",
                    OrchestratorUrl = "https://test.url.com",
                    EmailAddress = "test@example.com",
                    Password = "Parola123!"
                });

            Assert.Multiple(() =>
            {
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("honey-gain-box"));
                Assert.That(plan.EnvironmentVariables["EMAIL"], Is.EqualTo("test@example.com"));
                Assert.That(plan.EnvironmentVariables["PASSWORD"], Is.EqualTo("Parola123!"));
            });
        }

        [Test]
        public void GivenSettings_WhenApplyingTheCredentials_ThenTheContainerArgumentsAreAdded()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(
                plan,
                new GathererSettings
                {
                    DeviceName = "honey-gain-box",
                    OrchestratorApiKey = "Test1234!",
                    OrchestratorUrl = "https://test.url.com",
                    EmailAddress = "test@example.com",
                    Password = "Parola123!"
                });

            Assert.That(
                plan.Arguments,
                Is.EqualTo(new[]
                {
                    "-tou-accept",
                    "-email",
                    "test@example.com",
                    "-pass",
                    "Parola123!",
                    "-device",
                    "honey-gain-box"
                }));
        }

        [Test]
        public void GivenAPlan_WhenBuildingTheProotArguments_ThenTheSystemDirectoriesAreBoundAndTheEntrypointIsLast()
        {
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = Path.Combine(Path.GetTempPath(), "rootfs")
            };

            RuntimePlanBuilder.ApplyCredentials(
                plan,
                new GathererSettings
                {
                    DeviceName = "honey-gain-box",
                    OrchestratorApiKey = "Test1234!",
                    OrchestratorUrl = "https://test.url.com",
                    EmailAddress = "test@example.com",
                    Password = "Parola123!"
                });

            List<string> arguments = new(RuntimePlanBuilder.BuildProotArguments(plan));

            Assert.Multiple(() =>
            {
                Assert.That(
                    arguments,
                    Does.Contain(string.Concat("--rootfs=", plan.RuntimeRoot)));
                Assert.That(arguments, Does.Contain("--cwd=/app"));
                Assert.That(arguments, Does.Contain("--bind=/dev:/dev"));
                Assert.That(arguments, Does.Contain("--bind=/proc:/proc"));
                Assert.That(arguments, Does.Contain("--bind=/sys:/sys"));
                Assert.That(arguments, Does.Contain("/app/honeygain"));
                Assert.That(arguments[^1], Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenNameServers_WhenWritingTheResolverConfig_ThenTheyAreRecordedInTheGuestFileSystem()
        {
            string runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(runtimeRoot, "etc"));

            try
            {
                RuntimePlanBuilder.WriteResolverConfig(
                    runtimeRoot,
                    ["192.0.2.1", "198.51.100.1"]);

                string content = File.ReadAllText(Path.Combine(runtimeRoot, "etc", "resolv.conf"));

                Assert.Multiple(() =>
                {
                    Assert.That(content, Does.Contain("nameserver 192.0.2.1"));
                    Assert.That(content, Does.Contain("nameserver 198.51.100.1"));
                });
            }
            finally
            {
                Directory.Delete(runtimeRoot, true);
            }
        }

        [Test]
        public void GivenAGuestWithoutAnEtcDirectory_WhenWritingTheResolverConfig_ThenNothingIsWritten()
        {
            string runtimeRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(runtimeRoot);

            try
            {
                RuntimePlanBuilder.WriteResolverConfig(runtimeRoot, ["1.1.1.1"]);

                Assert.That(File.Exists(Path.Combine(runtimeRoot, "etc", "resolv.conf")), Is.False);
            }
            finally
            {
                Directory.Delete(runtimeRoot, true);
            }
        }
    }
}
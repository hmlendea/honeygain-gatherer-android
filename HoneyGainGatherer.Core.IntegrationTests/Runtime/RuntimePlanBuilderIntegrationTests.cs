using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Storage;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises runtime-plan composition against real files and the configured credentials.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlanBuilderIntegrationTests : IntegrationTestFixture
    {
        private TemporaryDirectory directory = null!;

        [SetUp]
        public void SetUp() => directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenAnImageDirectoryWithAnEntrypoint_WhenBuilding_ThenTheRuntimeRootIsTheImageRoot()
        {
            string imageDirectory = CreateImageDirectory();

            RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(imageDirectory);

            Assert.That(plan.RuntimeRoot, Is.EqualTo(Path.Combine(imageDirectory, "rootfs")));
        }

        [Test]
        public void GivenAnImageDirectoryWithAnEntrypoint_WhenBuilding_ThenThePlanStartsWithoutArguments()
        {
            RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(CreateImageDirectory());

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Is.Empty);
                Assert.That(plan.EnvironmentVariables, Is.Empty);
            });
        }

        [Test]
        public void GivenAnExistingPlan_WhenApplyingCredentials_ThenExistingArgumentsArePreserved()
        {
            RuntimeLaunchPlan plan = new();
            plan.Arguments.Add("existing");

            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);

            Assert.That(plan.Arguments[0], Is.EqualTo("existing"));
        }

        [Test]
        public void GivenAnExistingPlan_WhenApplyingCredentialsTwice_ThenBothCredentialSetsAreAppended()
        {
            RuntimeLaunchPlan plan = new();

            RuntimePlanBuilder.ApplyCredentials(plan, ValidSettings);
            RuntimePlanBuilder.ApplyCredentials(plan, CreateSettingsWithCredentials("other@example.com", "other-password"));

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Has.Count.EqualTo(14));
                Assert.That(plan.Arguments[^7], Is.EqualTo("-tou-accept"));
                Assert.That(plan.EnvironmentVariables[GathererEnvironmentVariables.Email], Is.EqualTo("other@example.com"));
            });
        }

        [Test]
        public void GivenAPlanWithNoArguments_WhenBuildingProotArguments_ThenTheEntryPointIsLast()
        {
            RuntimeLaunchPlan plan = new() { RuntimeRoot = directory.Combine("rootfs") };

            List<string> arguments = new(RuntimePlanBuilder.BuildProotArguments(plan));

            Assert.That(arguments[^1], Is.EqualTo("/app/honeygain"));
        }

        [Test]
        public void GivenAPlanWithSeveralArguments_WhenBuildingProotArguments_ThenTheirOrderIsPreserved()
        {
            RuntimeLaunchPlan plan = new() { RuntimeRoot = directory.Combine("rootfs") };
            plan.Arguments.AddRange(["first", "second", "third"]);

            List<string> arguments = new(RuntimePlanBuilder.BuildProotArguments(plan));

            Assert.That(arguments[^3..], Is.EqualTo(new[] { "first", "second", "third" }));
        }

        [Test]
        public void GivenAnEtcDirectory_WhenWritingAnEmptyNameServerList_ThenAnEmptyResolverFileIsCreated()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(root, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(root, []);

            Assert.That(File.ReadAllText(Path.Combine(root, "etc", "resolv.conf")), Is.EqualTo(Environment.NewLine));
        }

        [Test]
        public void GivenAnEtcDirectory_WhenWritingNameServersTwice_ThenTheSecondContentReplacesTheFirst()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(root, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1"]);
            RuntimePlanBuilder.WriteResolverConfig(root, ["198.51.100.1"]);

            string content = File.ReadAllText(Path.Combine(root, "etc", "resolv.conf"));

            Assert.Multiple(() =>
            {
                Assert.That(content, Does.Contain("198.51.100.1"));
                Assert.That(content, Does.Not.Contain("192.0.2.1"));
            });
        }

        [Test]
        public void GivenNameServersWithDuplicates_WhenWritingResolverConfig_ThenTheDuplicatesAreRetainedInOrder()
        {
            string root = directory.Combine("rootfs");
            Directory.CreateDirectory(Path.Combine(root, "etc"));

            RuntimePlanBuilder.WriteResolverConfig(root, ["192.0.2.1", "192.0.2.1"]);

            Assert.That(File.ReadAllLines(Path.Combine(root, "etc", "resolv.conf")), Is.EqualTo([
                "nameserver 192.0.2.1",
                "nameserver 192.0.2.1"]));
        }

        [Test]
        public void GivenAbsentArguments_WhenApplyingCredentials_ThenTheArgumentsAreValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => RuntimePlanBuilder.ApplyCredentials(null!, ValidSettings), Throws.ArgumentNullException);
                Assert.That(() => RuntimePlanBuilder.ApplyCredentials(new RuntimeLaunchPlan(), null!), Throws.ArgumentNullException);
                Assert.That(() => RuntimePlanBuilder.BuildProotArguments(null!).ToArray(), Throws.ArgumentNullException);
                Assert.That(() => RuntimePlanBuilder.WriteResolverConfig(directory.Path, null!), Throws.ArgumentNullException);
            });
        }

        private string CreateImageDirectory()
        {
            string imageDirectory = directory.Combine("image");
            string entrypoint = Path.Combine(imageDirectory, "rootfs", "app", "honeygain");

            Directory.CreateDirectory(Path.GetDirectoryName(entrypoint)!);
            File.WriteAllText(entrypoint, "binary");

            return imageDirectory;
        }

        private static HoneyGainGatherer.Core.Configuration.GathererSettings CreateSettingsWithCredentials(
            string email,
            string password)
        {
            HoneyGainGatherer.Core.Configuration.GathererSettings settings = ValidSettings;
            settings.EmailAddress = email;
            settings.Password = password;
            return settings;
        }
    }
}

using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the mutable collections of the runtime launch plan.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeLaunchPlanTests
    {
        [Test]
        public void GivenAFreshPlan_WhenInspecting_ThenEveryCollectionIsEmptyAndTheRootIsBlank()
        {
            RuntimeLaunchPlan plan = new();

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Is.Empty);
                Assert.That(plan.EnvironmentVariables, Is.Empty);
                Assert.That(plan.RuntimeRoot, Is.Empty);
            });
        }

        [Test]
        public void GivenTwoPlans_WhenAddingAnArgumentToTheFirst_ThenTheSecondIsUnaffected()
        {
            RuntimeLaunchPlan first = new();
            RuntimeLaunchPlan second = new();

            first.Arguments.Add("-tou-accept");
            first.EnvironmentVariables["EMAIL"] = "test@example.com";

            Assert.Multiple(() =>
            {
                Assert.That(second.Arguments, Is.Empty);
                Assert.That(second.EnvironmentVariables, Is.Empty);
                Assert.That(first.Arguments, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void GivenAPlan_WhenSettingTheRuntimeRoot_ThenItIsRetained()
        {
            RuntimeLaunchPlan plan = new()
            {
                RuntimeRoot = "/data/app/images/linux-arm64-abc/rootfs"
            };

            Assert.That(plan.RuntimeRoot, Is.EqualTo("/data/app/images/linux-arm64-abc/rootfs"));
        }

        [Test]
        public void GivenAPlan_WhenOverwritingAnEnvironmentVariable_ThenTheLatestValueWins()
        {
            RuntimeLaunchPlan plan = new();
            plan.EnvironmentVariables["DEVICE_NAME"] = "honey-gain-box";
            plan.EnvironmentVariables["DEVICE_NAME"] = "solaire-box";

            Assert.Multiple(() =>
            {
                Assert.That(plan.EnvironmentVariables, Has.Count.EqualTo(1));
                Assert.That(plan.EnvironmentVariables["DEVICE_NAME"], Is.EqualTo("solaire-box"));
            });
        }
    }
}

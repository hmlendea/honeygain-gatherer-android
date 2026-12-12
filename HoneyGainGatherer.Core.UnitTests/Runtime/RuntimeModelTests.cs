using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the default and value semantics of runtime models.
    /// </summary>
    [TestFixture]
    public sealed class RuntimeModelTests
    {
        [Test]
        public void GivenAPlatform_WhenAssigningAnArchitecture_ThenTheArchitectureIsRetained()
        {
            RuntimePlatform platform = new()
            {
                Architecture = "arm64"
            };

            Assert.That(platform.Architecture, Is.EqualTo("arm64"));
        }

        [Test]
        public void GivenTwoLaunchPlans_WhenComparingReferences_ThenTheyAreDifferentObjects()
        {
            RuntimeLaunchPlan first = new();
            RuntimeLaunchPlan second = new();

            Assert.That(first, Is.Not.SameAs(second));
        }

        [Test]
        public void GivenAPlanWithArguments_WhenClearingArguments_ThenTheEnvironmentRemains()
        {
            RuntimeLaunchPlan plan = new();
            plan.Arguments.Add("-device");
            plan.EnvironmentVariables["EMAIL"] = "solaire@example.org";

            plan.Arguments.Clear();

            Assert.Multiple(() =>
            {
                Assert.That(plan.Arguments, Is.Empty);
                Assert.That(plan.EnvironmentVariables, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void GivenAPlatform_WhenChangingItsArchitectureToAnEmptyValue_ThenTheLabelReflectsIt()
        {
            RuntimePlatform platform = new()
            {
                Architecture = string.Empty
            };

            Assert.That(platform.CreateLabel(), Is.EqualTo("linux-"));
        }
    }
}

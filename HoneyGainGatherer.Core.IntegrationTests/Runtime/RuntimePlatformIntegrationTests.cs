using System;

using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises processor architecture normalisation through the runtime platform boundary.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlatformIntegrationTests
    {
        [TestCase("arm64", "arm64", "linux-arm64")]
        [TestCase("ARM64", "arm64", "linux-arm64")]
        [TestCase("arm64-v8a", "arm64", "linux-arm64")]
        [TestCase("aarch64", "arm64", "linux-arm64")]
        public void GivenAnArm64Architecture_WhenCreatingAPlatform_ThenTheCanonicalPlatformIsReturned(
            string architecture,
            string expectedArchitecture,
            string expectedLabel)
        {
            RuntimePlatform platform = RuntimePlatform.FromArchitecture(architecture);

            Assert.Multiple(() =>
            {
                Assert.That(platform.Architecture, Is.EqualTo(expectedArchitecture));
                Assert.That(platform.CreateLabel(), Is.EqualTo(expectedLabel));
            });
        }

        [TestCase("arm", "arm", "linux-arm")]
        [TestCase("ARMEABI-V7A", "arm", "linux-arm")]
        [TestCase("armv7l", "arm", "linux-arm")]
        public void GivenAnArmArchitecture_WhenCreatingAPlatform_ThenTheCanonicalPlatformIsReturned(
            string architecture,
            string expectedArchitecture,
            string expectedLabel)
        {
            RuntimePlatform platform = RuntimePlatform.FromArchitecture(architecture);

            Assert.Multiple(() =>
            {
                Assert.That(platform.Architecture, Is.EqualTo(expectedArchitecture));
                Assert.That(platform.CreateLabel(), Is.EqualTo(expectedLabel));
            });
        }

        [TestCase("x86_64")]
        [TestCase("AMD64")]
        public void GivenAnAmd64Architecture_WhenCreatingAPlatform_ThenTheCanonicalPlatformIsReturned(string architecture)
            => Assert.That(RuntimePlatform.FromArchitecture(architecture).CreateLabel(), Is.EqualTo("linux-amd64"));

        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankArchitecture_WhenCreatingAPlatform_ThenAnArgumentExceptionIsThrown(string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.ArgumentException);

        [TestCase("mips")]
        [TestCase("riscv64")]
        [TestCase("x86")]
        public void GivenAnUnsupportedArchitecture_WhenCreatingAPlatform_ThenAnArgumentOutOfRangeExceptionIsThrown(string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [Test]
        public void GivenAnArchitectureWithSurroundingSpaces_WhenCreatingAPlatform_ThenTheSpacesAreIgnored()
            => Assert.That(
                RuntimePlatform.FromArchitecture("  arm64  ").Architecture,
                Is.EqualTo("arm64"));

        [Test]
        public void GivenAPlatformWithAnEmptyArchitecture_WhenCreatingALabel_ThenTheLinuxPrefixIsStillUsed()
        {
            RuntimePlatform platform = new();

            Assert.That(platform.CreateLabel(), Is.EqualTo("linux-"));
        }

        [Test]
        public void GivenTwoPlatformsFromEquivalentArchitectures_WhenComparingLabels_ThenTheLabelsMatch()
        {
            RuntimePlatform first = RuntimePlatform.FromArchitecture("aarch64");
            RuntimePlatform second = RuntimePlatform.FromArchitecture("ARM64");

            Assert.That(first.CreateLabel(), Is.EqualTo(second.CreateLabel()));
        }
    }
}
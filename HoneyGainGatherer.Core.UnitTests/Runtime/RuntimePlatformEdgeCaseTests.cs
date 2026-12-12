using System;

using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies validation and normalisation at runtime-platform boundaries.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlatformEdgeCaseTests
    {
        [TestCase(" ARM64 ", ExpectedResult = "arm64")]
        [TestCase("ArMeAbI-V7A", ExpectedResult = "arm")]
        [TestCase(" AMD64 ", ExpectedResult = "amd64")]
        public string GivenAWhitespaceOrMixedCaseArchitecture_WhenMappingIt_ThenTheCanonicalArchitectureIsReturned(
            string architecture)
            => RuntimePlatform.FromArchitecture(architecture).Architecture;

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void GivenAMissingArchitecture_WhenMappingIt_ThenAnArgumentExceptionIsThrown(string? architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture!),
                Throws.InstanceOf<ArgumentException>());

        [TestCase("mips")]
        [TestCase("riscv64")]
        [TestCase("x86")]
        public void GivenAnUnknownArchitecture_WhenMappingIt_ThenAnArgumentOutOfRangeExceptionIsThrown(
            string architecture)
            => Assert.That(
                () => RuntimePlatform.FromArchitecture(architecture),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [Test]
        public void GivenAnArmPlatform_WhenCreatingItsLabel_ThenTheLinuxPrefixIsUsed()
        {
            RuntimePlatform platform = RuntimePlatform.FromArchitecture("armeabi-v7a");

            Assert.That(platform.CreateLabel(), Is.EqualTo("linux-arm"));
        }

        [Test]
        public void GivenAPlatform_WhenChangingItsArchitecture_ThenTheLabelUsesTheCurrentValue()
        {
            RuntimePlatform platform = new()
            {
                Architecture = "amd64"
            };
            platform.Architecture = "arm64";

            Assert.That(platform.CreateLabel(), Is.EqualTo("linux-arm64"));
        }
    }
}

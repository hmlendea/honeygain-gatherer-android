using System;

using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the platform description that matches a processor architecture.
    /// </summary>
    [TestFixture]
    public sealed class RuntimePlatformTests
    {
        [TestCase("arm64-v8a", ExpectedResult = "arm64")]
        [TestCase("aarch64", ExpectedResult = "arm64")]
        [TestCase("arm64", ExpectedResult = "arm64")]
        [TestCase("armeabi-v7a", ExpectedResult = "arm")]
        [TestCase("x86_64", ExpectedResult = "amd64")]
        public string FromArchitecture_MapsTheDeviceArchitecture(string deviceArchitecture)
            => RuntimePlatform.FromArchitecture(deviceArchitecture).Architecture;

        [Test]
        public void FromArchitecture_RejectsAnUnsupportedArchitecture()
            => Assert.That(
                () => RuntimePlatform.FromArchitecture("mips"),
                Throws.TypeOf<ArgumentOutOfRangeException>());

        [Test]
        public void CreateLabel_UsesTheLinuxOperatingSystemName()
            => Assert.That(
                RuntimePlatform.FromArchitecture("arm64-v8a").CreateLabel(),
                Is.EqualTo("linux-arm64"));
    }
}
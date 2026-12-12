using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the names of the environment variables that the image reads.
    /// </summary>
    [TestFixture]
    public sealed class GathererEnvironmentVariablesTests
    {
        [Test]
        public void GivenTheEnvironmentVariables_WhenInspecting_ThenTheExpectedNamesAreReturned()
        {
            Assert.Multiple(() =>
            {
                Assert.That(GathererEnvironmentVariables.Email, Is.EqualTo("EMAIL"));
                Assert.That(GathererEnvironmentVariables.Password, Is.EqualTo("PASSWORD"));
                Assert.That(GathererEnvironmentVariables.DeviceName, Is.EqualTo("DEVICE_NAME"));
            });
        }

        [Test]
        public void GivenTheEnvironmentVariables_WhenInspecting_ThenEveryNameIsDistinct()
        {
            string[] names =
            [
                GathererEnvironmentVariables.Email,
                GathererEnvironmentVariables.Password,
                GathererEnvironmentVariables.DeviceName
            ];

            Assert.Multiple(() =>
            {
                Assert.That(names, Has.All.Not.Empty);
                Assert.That(names, Has.Exactly(3).Items);
                Assert.That(names, Is.Unique);
            });
        }

        [Test]
        public void GivenTheEnvironmentVariables_WhenReadTwice_ThenTheSameValueIsReturned()
        {
            Assert.Multiple(() =>
            {
                Assert.That(GathererEnvironmentVariables.Email, Is.EqualTo(GathererEnvironmentVariables.Email));
                Assert.That(GathererEnvironmentVariables.Password, Is.EqualTo(GathererEnvironmentVariables.Password));
            });
        }
    }
}

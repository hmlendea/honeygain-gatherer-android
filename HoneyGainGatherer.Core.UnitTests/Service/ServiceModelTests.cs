using HoneyGainGatherer.Core.Service;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Service
{
    /// <summary>
    /// Verifies the value and property semantics of service models.
    /// </summary>
    [TestFixture]
    public sealed class ServiceModelTests
    {
        [Test]
        public void GivenAccountCredentials_WhenInspecting_ThenTheCredentialsAreRetained()
        {
            AccountCredentials credentials = new("elodia@example.com", "P@ssw0rd!");

            Assert.Multiple(() =>
            {
                Assert.That(credentials.EmailAddress, Is.EqualTo("elodia@example.com"));
                Assert.That(credentials.Password, Is.EqualTo("P@ssw0rd!"));
            });
        }

        [Test]
        public void GivenAnImageStartResult_WhenInspecting_ThenTheMessageAndExecutionAreRetained()
        {
            ImageStartResult result = new("The image is running.", null);

            Assert.Multiple(() =>
            {
                Assert.That(result.Message, Is.EqualTo("The image is running."));
                Assert.That(result.Execution, Is.Null);
            });
        }

        [Test]
        public void GivenAGathererRunReport_WhenInspecting_ThenEveryValueIsRetained()
        {
            GathererRunReport report = new("sha256:abc", true, 613, "The image is running.", null);

            Assert.Multiple(() =>
            {
                Assert.That(report.ImageDigest, Is.EqualTo("sha256:abc"));
                Assert.That(report.IsUpdate, Is.True);
                Assert.That(report.ExtractedBytes, Is.EqualTo(613));
                Assert.That(report.Message, Is.EqualTo("The image is running."));
                Assert.That(report.Execution, Is.Null);
            });
        }

        [Test]
        public void GivenTwoImageStartResultsWithTheSameValues_WhenComparing_ThenTheyAreEqual()
        {
            ImageStartResult first = new("The image is running.", null);
            ImageStartResult second = new("The image is running.", null);

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void GivenTwoRunReportsWithDifferentUpdateStates_WhenComparing_ThenTheyAreNotEqual()
        {
            GathererRunReport first = new("sha256:abc", true, 613, "Running", null);
            GathererRunReport second = new("sha256:abc", false, 613, "Running", null);

            Assert.That(first, Is.Not.EqualTo(second));
        }
    }
}

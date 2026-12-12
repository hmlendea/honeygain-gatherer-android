using HoneyGainGatherer.Core.Logging;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Logging
{
    /// <summary>
    /// Verifies the value semantics of a progress report.
    /// </summary>
    [TestFixture]
    public sealed class GathererProgressTests
    {
        [Test]
        public void GivenAProgressReport_WhenInspecting_ThenTheMessageAndFractionAreRetained()
        {
            GathererProgress progress = new("Downloading layer 2 of 4.", 0.5);

            Assert.Multiple(() =>
            {
                Assert.That(progress.Message, Is.EqualTo("Downloading layer 2 of 4."));
                Assert.That(progress.Fraction, Is.EqualTo(0.5));
            });
        }

        [Test]
        public void GivenAnIndeterminateProgressReport_WhenInspecting_ThenTheFractionIsNull()
        {
            GathererProgress progress = new("Resolving the image.", null);

            Assert.That(progress.Fraction, Is.Null);
        }

        [Test]
        public void GivenTwoReportsWithTheSameValues_WhenComparing_ThenTheyAreEqual()
        {
            GathererProgress first = new("Downloading", 0.25);
            GathererProgress second = new("Downloading", 0.25);

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo(second));
                Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            });
        }

        [Test]
        public void GivenTwoReportsWithDifferentFractions_WhenComparing_ThenTheyAreNotEqual()
        {
            GathererProgress first = new("Downloading", 0.25);
            GathererProgress second = new("Downloading", 0.75);

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void GivenAReport_WhenConvertingToItsString_ThenTheMessageIsReturned()
        {
            GathererProgress progress = new("Downloading", 0.5);

            Assert.That(progress.ToString(), Does.Contain("Downloading"));
        }
    }
}

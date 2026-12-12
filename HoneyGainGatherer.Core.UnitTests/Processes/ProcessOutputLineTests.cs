using HoneyGainGatherer.Core.Processes;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Processes
{
    /// <summary>
    /// Verifies the value semantics of a process output line.
    /// </summary>
    [TestFixture]
    public sealed class ProcessOutputLineTests
    {
        [Test]
        public void GivenALine_WhenInspecting_ThenTheTextIsRetained()
        {
            ProcessOutputLine line = new("Downloading layer 1 of 4.");

            Assert.That(line.Text, Is.EqualTo("Downloading layer 1 of 4."));
        }

        [Test]
        public void GivenTwoLinesWithTheSameText_WhenComparing_ThenTheyAreEqual()
        {
            ProcessOutputLine first = new("image output");
            ProcessOutputLine second = new("image output");

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo(second));
                Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            });
        }

        [Test]
        public void GivenTwoLinesWithDifferentText_WhenComparing_ThenTheyAreNotEqual()
        {
            ProcessOutputLine first = new("image output");
            ProcessOutputLine second = new("other output");

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.Not.EqualTo(second));
                Assert.That(first == second, Is.False);
            });
        }

        [Test]
        public void GivenALine_WhenConvertingToItsString_ThenTheTextIsReturned()
        {
            ProcessOutputLine line = new("image output");

            Assert.That(line.ToString(), Does.Contain("image output"));
        }
    }
}

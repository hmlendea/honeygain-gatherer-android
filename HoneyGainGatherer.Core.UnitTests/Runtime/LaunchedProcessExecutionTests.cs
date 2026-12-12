using System;

using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Runtime
{
    /// <summary>
    /// Verifies the lifecycle and event forwarding of a launched process execution.
    /// </summary>
    [TestFixture]
    public sealed class LaunchedProcessExecutionTests
    {
        [Test]
        public void GivenARunningProcess_WhenCreatingAnExecution_ThenItIsRunningAndExposesTheExitCode()
        {
            StubLaunchedProcess process = new()
            {
                HasTerminated = false,
                ExitCode = int.MinValue
            };
            LaunchedProcessExecution execution = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsRunning, Is.True);
                Assert.That(execution.ExitCode, Is.EqualTo(int.MinValue));
            });
        }

        [Test]
        public void GivenATerminatedProcess_WhenCreatingAnExecution_ThenItIsNotRunning()
        {
            StubLaunchedProcess process = new()
            {
                HasTerminated = true,
                ExitCode = 613
            };
            LaunchedProcessExecution execution = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsRunning, Is.False);
                Assert.That(execution.ExitCode, Is.EqualTo(613));
            });
        }

        [Test]
        public void GivenAProcess_WhenWaitingForStartup_ThenTheProcessWaitMethodIsUsed()
        {
            StubLaunchedProcess process = new() { HasTerminated = true };
            LaunchedProcessExecution execution = new(process);
            TimeSpan window = TimeSpan.FromSeconds(7);

            bool terminated = execution.WaitForStartup(window);

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.True);
                Assert.That(process.LastTimeout, Is.EqualTo(window));
            });
        }

        [Test]
        public void GivenAProcess_WhenStopping_ThenItIsTerminatedAndTheTerminatedEventIsRaised()
        {
            StubLaunchedProcess process = new() { ExitCode = 613 };
            LaunchedProcessExecution execution = new(process);
            int eventExitCode = int.MinValue;
            execution.Terminated += (sender, exitCode) => eventExitCode = exitCode;

            execution.Stop();

            Assert.Multiple(() =>
            {
                Assert.That(process.TerminateCount, Is.EqualTo(1));
                Assert.That(eventExitCode, Is.EqualTo(613));
                Assert.That(execution.IsRunning, Is.False);
            });
        }

        [Test]
        public void GivenAProcess_WhenDisposedTwice_ThenItIsStoppedAndDisposedOnlyOnce()
        {
            StubLaunchedProcess process = new() { ExitCode = 0 };
            LaunchedProcessExecution execution = new(process);

            execution.Dispose();
            execution.Dispose();

            Assert.Multiple(() =>
            {
                Assert.That(process.TerminateCount, Is.EqualTo(1));
                Assert.That(process.WasDisposed, Is.True);
            });
        }

        [Test]
        public void GivenAMissingProcess_WhenConstructingAnExecution_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => new LaunchedProcessExecution(null!),
                Throws.ArgumentNullException);
    }
}

using System;

using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Processes;
using HoneyGainGatherer.Core.Runtime;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Runtime
{
    /// <summary>
    /// Exercises the runtime execution wrapper over a scripted launched process.
    /// </summary>
    [TestFixture]
    public sealed class LaunchedProcessExecutionIntegrationTests
    {
        [Test]
        public void GivenARunningProcess_WhenCreatingAnExecution_ThenItIsRunning()
        {
            RecordingLaunchedProcess process = new(false, 0);
            LaunchedProcessExecution execution = new(process);

            Assert.That(execution.IsRunning, Is.True);
        }

        [Test]
        public void GivenATerminatedProcess_WhenCreatingAnExecution_ThenItIsNotRunning()
        {
            RecordingLaunchedProcess process = new(true, 613);
            LaunchedProcessExecution execution = new(process);

            Assert.Multiple(() =>
            {
                Assert.That(execution.IsRunning, Is.False);
                Assert.That(execution.ExitCode, Is.EqualTo(613));
            });
        }

        [Test]
        public void GivenAProcess_WhenWaitingForStartup_ThenTheTimeoutIsForwarded()
        {
            RecordingLaunchedProcess process = new(false, 0);
            LaunchedProcessExecution execution = new(process);

            bool terminated = execution.WaitForStartup(TimeSpan.FromMilliseconds(613));

            Assert.Multiple(() =>
            {
                Assert.That(terminated, Is.False);
                Assert.That(process.LastTimeout, Is.EqualTo(TimeSpan.FromMilliseconds(613)));
            });
        }

        [Test]
        public void GivenAProcess_WhenStopping_ThenTerminationIsRequestedAndPublished()
        {
            RecordingLaunchedProcess process = new(false, 613);
            LaunchedProcessExecution execution = new(process);
            int? observedExitCode = null;
            execution.Terminated += (sender, exitCode) => observedExitCode = exitCode;

            execution.Stop();

            Assert.Multiple(() =>
            {
                Assert.That(process.IsTerminationRequested, Is.True);
                Assert.That(observedExitCode, Is.EqualTo(613));
            });
        }

        [Test]
        public void GivenAProcess_WhenDisposing_ThenTheProcessIsStoppedAndDisposed()
        {
            RecordingLaunchedProcess process = new(false, 0);
            LaunchedProcessExecution execution = new(process);

            execution.Dispose();

            Assert.Multiple(() =>
            {
                Assert.That(process.IsTerminationRequested, Is.True);
                Assert.That(process.IsDisposed, Is.True);
            });
        }

        [Test]
        public void GivenAnExecution_WhenDisposingTwice_ThenTheProcessIsDisposedOnlyOnce()
        {
            RecordingLaunchedProcess process = new(false, 0);
            LaunchedProcessExecution execution = new(process);

            execution.Dispose();
            execution.Dispose();

            Assert.That(process.IsDisposed, Is.True);
        }

        [Test]
        public void GivenAProcessOutputLine_WhenProduced_ThenTheExecutionForwardsIt()
        {
            RecordingLaunchedProcess process = new(false, 0);
            LaunchedProcessExecution execution = new(process);
            ProcessOutputLine? observed = null;
            execution.OutputLineProduced += (sender, line) => observed = line;

            process.EmitOutput("runtime output");

            Assert.That(observed?.Text, Is.EqualTo("runtime output"));
        }

        [Test]
        public void GivenAnAbsentProcess_WhenConstructing_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(() => new LaunchedProcessExecution(null!), Throws.ArgumentNullException);
    }
}

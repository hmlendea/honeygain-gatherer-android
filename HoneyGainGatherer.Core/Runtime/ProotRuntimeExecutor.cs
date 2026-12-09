using System;
using System.Collections.Generic;
using System.IO;

using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Processes;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Starts the extracted image through proot, a user-space chroot that needs no superuser access.
    /// </summary>
    public sealed class ProotRuntimeExecutor : IRuntimeExecutor
    {
        private readonly IProcessLauncher processLauncher;
        private readonly IGathererLog log;
        private readonly string prootPath;
        private readonly string prootLoaderPath;
        private readonly string prootTemporaryDirectory;
        private readonly IEnumerable<string> nameServers;

        /// <summary>
        /// Initialises a new instance of the <see cref="ProotRuntimeExecutor"/> class.
        /// </summary>
        /// <param name="processLauncher">The launcher that starts proot.</param>
        /// <param name="log">The log that receives the output of the image.</param>
        /// <param name="prootPath">The path of the proot executable, which is started from the application's native library directory.</param>
        /// <param name="prootLoaderPath">The path of the proot loader that proot injects into the traced process.</param>
        /// <param name="prootTemporaryDirectory">The writable directory that proot uses for its own temporary files.</param>
        /// <param name="nameServers">The name servers that the guest file system resolves DNS with.</param>
        public ProotRuntimeExecutor(
            IProcessLauncher processLauncher,
            IGathererLog log,
            string prootPath,
            string prootLoaderPath,
            string prootTemporaryDirectory,
            IEnumerable<string> nameServers)
        {
            ArgumentNullException.ThrowIfNull(processLauncher);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootLoaderPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(prootTemporaryDirectory);
            ArgumentNullException.ThrowIfNull(nameServers);

            this.processLauncher = processLauncher;
            this.log = log;
            this.prootPath = prootPath;
            this.prootLoaderPath = prootLoaderPath;
            this.prootTemporaryDirectory = prootTemporaryDirectory;
            this.nameServers = nameServers;
        }

        /// <inheritdoc/>
        public string Description => "proot, a user-space chroot that needs no superuser access";

        /// <inheritdoc/>
        public IRuntimeExecution Start(RuntimeLaunchPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);

            RuntimePlanBuilder.WriteResolverConfig(plan.RuntimeRoot, nameServers);
            Directory.CreateDirectory(prootTemporaryDirectory);

            ProcessLaunchRequest request = new()
            {
                ExecutablePath = prootPath,
                WorkingDirectory = GetProotDirectory()
            };

            foreach (KeyValuePair<string, string> variable in plan.EnvironmentVariables)
            {
                request.EnvironmentVariables[variable.Key] = variable.Value;
            }

            request.EnvironmentVariables["PROOT_LOADER"] = prootLoaderPath;
            request.EnvironmentVariables["PROOT_TMP_DIR"] = prootTemporaryDirectory;

            // proot and its dependencies live in the native library directory of the application, which the
            // device linker does not search by default for a spawned process.
            if (Path.GetDirectoryName(prootPath) is string libraryDirectory)
            {
                request.EnvironmentVariables["LD_LIBRARY_PATH"] = libraryDirectory;
            }

            foreach (string argument in RuntimePlanBuilder.BuildProotArguments(plan))
            {
                request.Arguments.Add(argument);
            }

            log.WriteInfo(
                GathererOperation.ImageExecution,
                "Starting the image through proot, the user-space chroot.");

            ILaunchedProcess process = processLauncher.Start(request);
            LaunchedProcessExecution execution = new(process);

            execution.OutputLineProduced += OnOutputLineProduced;

            return execution;
        }

        private void OnOutputLineProduced(object? sender, ProcessOutputLine line)
            => log.WriteRuntimeOutput(GathererOperation.ImageExecution, line.Text);

        private string GetProotDirectory()
        {
            string? prootDirectory = Path.GetDirectoryName(prootPath);

            if (prootDirectory is null)
            {
                return string.Empty;
            }

            return prootDirectory;
        }
    }
}

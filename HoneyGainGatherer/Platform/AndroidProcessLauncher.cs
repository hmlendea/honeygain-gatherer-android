using System;
using System.Collections.Generic;
using System.Diagnostics;

using HoneyGainGatherer.Core.Processes;

using DiagnosticsProcess = System.Diagnostics.Process;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Starts the processes of the gatherer.
    /// </summary>
    public sealed class AndroidProcessLauncher : IProcessLauncher
    {
        /// <inheritdoc/>
        public ILaunchedProcess Start(ProcessLaunchRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.ExecutablePath))
            {
                throw new ArgumentException("The executable path must be provided.", nameof(request));
            }

            ProcessStartInfo startInfo = CreateStartInfo(request);

            DiagnosticsProcess process = new()
            {
                StartInfo = startInfo,
                EnableRaisingEvents = true
            };

            SystemProcess launchedProcess = new(process);
            process.Start();

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            return launchedProcess;
        }

        private static ProcessStartInfo CreateStartInfo(ProcessLaunchRequest request)
        {
            ProcessStartInfo startInfo = new(request.ExecutablePath)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (!string.IsNullOrWhiteSpace(request.WorkingDirectory))
            {
                startInfo.WorkingDirectory = request.WorkingDirectory;
            }

            foreach (string argument in request.Arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            foreach (KeyValuePair<string, string> variable in request.EnvironmentVariables)
            {
                startInfo.Environment[variable.Key] = variable.Value;
            }

            return startInfo;
        }
    }
}
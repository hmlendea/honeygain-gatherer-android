using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Builds the plan that starts the extracted image.
    /// </summary>
    public static class RuntimePlanBuilder
    {
        private const string EntrypointRelativePath = "app/honeygain";
        private const string WorkingDirectoryRelativePath = "app";

        /// <summary>
        /// Builds the plan of one extracted image version.
        /// </summary>
        /// <param name="imageDirectory">The directory that holds the extracted image.</param>
        /// <returns>The plan that starts the image.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the image does not contain a runnable entry point.</exception>
        public static RuntimeLaunchPlan Build(string imageDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imageDirectory);

            string runtimeRoot = GathererPaths.GetRuntimeRoot(imageDirectory);
            string executablePath = Path.Combine(runtimeRoot, EntrypointRelativePath);

            if (!File.Exists(executablePath))
            {
                throw new InvalidOperationException("The extracted image does not contain the expected entry point.");
            }

            return new RuntimeLaunchPlan
            {
                RuntimeRoot = runtimeRoot
            };
        }

        /// <summary>
        /// Adds the command-line arguments and the environment that the image reads.
        /// </summary>
        /// <param name="plan">The plan to extend.</param>
        /// <param name="settings">The settings that hold the credentials.</param>
        public static void ApplyCredentials(RuntimeLaunchPlan plan, GathererSettings settings)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ArgumentNullException.ThrowIfNull(settings);

            plan.Arguments.Add("-tou-accept");
            plan.Arguments.Add("-email");
            plan.Arguments.Add(settings.EmailAddress);
            plan.Arguments.Add("-pass");
            plan.Arguments.Add(settings.Password);
            plan.Arguments.Add("-device");
            plan.Arguments.Add(settings.DeviceName);

            plan.EnvironmentVariables[GathererEnvironmentVariables.Email] = settings.EmailAddress;
            plan.EnvironmentVariables[GathererEnvironmentVariables.Password] = settings.Password;
            plan.EnvironmentVariables[GathererEnvironmentVariables.DeviceName] = settings.DeviceName;
        }

        /// <summary>
        /// Builds the argument list that runs the image through proot, which needs no superuser access.
        /// </summary>
        /// <param name="plan">The plan that describes the image.</param>
        /// <returns>The proot arguments, ending with the entry point and its arguments.</returns>
        public static IReadOnlyList<string> BuildProotArguments(RuntimeLaunchPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);

            List<string> arguments =
            [
                string.Concat("--rootfs=", plan.RuntimeRoot),
                string.Concat("--cwd=/", WorkingDirectoryRelativePath),
                "--kill-on-exit",
                "--link2symlink",
                "--bind=/dev:/dev",
                "--bind=/proc:/proc",
                "--bind=/sys:/sys",
                string.Concat('/', EntrypointRelativePath)
            ];

            foreach (string argument in plan.Arguments)
            {
                arguments.Add(argument);
            }

            return arguments;
        }

        /// <summary>
        /// Writes the resolver configuration of the guest file system, so that the image can resolve DNS.
        /// </summary>
        /// <param name="runtimeRoot">The runtime root of the image.</param>
        /// <param name="nameServers">The name servers to record.</param>
        public static void WriteResolverConfig(string runtimeRoot, IEnumerable<string> nameServers)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(runtimeRoot);
            ArgumentNullException.ThrowIfNull(nameServers);

            string etcDirectory = Path.Combine(runtimeRoot, "etc");

            if (!Directory.Exists(etcDirectory))
            {
                return;
            }

            string content = string.Concat(
                string.Join(Environment.NewLine, nameServers.Select(nameServer => $"nameserver {nameServer}")),
                Environment.NewLine);

            File.WriteAllText(Path.Combine(etcDirectory, "resolv.conf"), content);
        }

        /// <summary>
        /// Gets the relative path of the entry point that the image declares.
        /// </summary>
        public static string Entrypoint => EntrypointRelativePath;
    }
}
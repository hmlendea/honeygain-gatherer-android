using System;
using System.Collections.Generic;

namespace HoneyGainGatherer.Core.Runtime
{
    /// <summary>
    /// Describes the architecture of the device on which the gatherer runs.
    /// </summary>
    public sealed class RuntimePlatform
    {
        /// <summary>
        /// Gets or sets the registry architecture that matches the device, such as <c>arm64</c>.
        /// </summary>
        public string Architecture { get; set; } = string.Empty;

        /// <summary>
        /// Creates the platform description that matches a processor architecture.
        /// </summary>
        /// <param name="architecture">The architecture of the device, such as <c>arm64-v8a</c> or <c>x86_64</c>.</param>
        /// <returns>The platform description.</returns>
        public static RuntimePlatform FromArchitecture(string architecture)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(architecture);

            string normalised = architecture.Trim().ToLowerInvariant();

            RuntimePlatform platform = new();

            switch (normalised)
            {
                case "arm64":
                case "arm64-v8a":
                case "aarch64":
                    platform.Architecture = "arm64";
                    break;

                case "arm":
                case "armeabi-v7a":
                case "armv7l":
                    platform.Architecture = "arm";
                    break;

                case "x86_64":
                case "amd64":
                    platform.Architecture = "amd64";
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(architecture),
                        architecture,
                        "The processor architecture is not supported by the image.");
            }

            return platform;
        }

        /// <summary>
        /// Builds the platform label that names one image version on disk.
        /// </summary>
        /// <returns>The platform label.</returns>
        public string CreateLabel() => string.Concat("linux-", Architecture);
    }
}
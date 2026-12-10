using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Provides deterministic access to embedded repository sources and project files.
    /// </summary>
    public static class ArchitectureResources
    {
        /// <summary>
        /// Gets the prefix of embedded production sources.
        /// </summary>
        public static string ProductionSourcePrefix => "ProductionSources/";

        /// <summary>
        /// Gets the prefix of embedded unit-test sources.
        /// </summary>
        public static string UnitTestSourcePrefix => "UnitTestSources/";

        /// <summary>
        /// Gets the prefix of embedded project files.
        /// </summary>
        public static string ProjectFilePrefix => "ProjectFiles/";

        /// <summary>
        /// Returns embedded paths under a prefix in deterministic order.
        /// </summary>
        public static IEnumerable<string> GetPaths(string prefix)
            => typeof(ArchitectureResources).Assembly
                .GetManifestResourceNames()
                .Select(Normalise)
                .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
                .Select(name => name[prefix.Length..])
                .OrderBy(path => path, StringComparer.Ordinal);

        /// <summary>
        /// Reads an embedded repository resource.
        /// </summary>
        public static string Read(string prefix, string path)
        {
            string expectedName = Normalise(prefix + path);

            foreach (string resourceName in typeof(ArchitectureResources).Assembly.GetManifestResourceNames())
            {
                if (!string.Equals(Normalise(resourceName), expectedName, StringComparison.Ordinal))
                {
                    continue;
                }

                Stream? stream = typeof(ArchitectureResources).Assembly.GetManifestResourceStream(resourceName);

                if (stream is null)
                {
                    throw new InvalidOperationException(string.Concat("Embedded resource could not be opened: ", expectedName));
                }

                using (stream)
                using (StreamReader reader = new(stream))
                {
                    return reader.ReadToEnd();
                }
            }

            throw new InvalidOperationException(string.Concat("Embedded resource was not found: ", expectedName));
        }

        /// <summary>
        /// Returns the type name represented by a source file path.
        /// </summary>
        public static string GetFileStem(string path)
        {
            int separator = path.LastIndexOf('/');
            string fileName = path[(separator + 1)..];
            int extension = fileName.LastIndexOf('.');

            return fileName[..extension];
        }

        private static string Normalise(string value)
            => value.Replace('\\', '/');
    }
}

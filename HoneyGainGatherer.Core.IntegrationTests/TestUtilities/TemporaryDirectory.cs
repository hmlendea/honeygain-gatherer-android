using System;
using System.IO;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Creates an isolated temporary directory that is removed when the test ends.
    /// </summary>
    public sealed class TemporaryDirectory : IDisposable
    {
        private bool isDisposed;

        /// <summary>
        /// Initialises a new instance of the <see cref="TemporaryDirectory"/> class.
        /// </summary>
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());

            Directory.CreateDirectory(Path);
        }

        /// <summary>
        /// Gets the absolute path of the temporary directory.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Builds a path inside the temporary directory.
        /// </summary>
        /// <param name="segments">The path segments, in order.</param>
        /// <returns>The combined absolute path.</returns>
        public string Combine(params string[] segments)
        {
            string[] parts = new string[segments.Length + 1];
            parts[0] = Path;

            for (int index = 0; index < segments.Length; index++)
            {
                parts[index + 1] = segments[index];
            }

            return System.IO.Path.Combine(parts);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;

            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}
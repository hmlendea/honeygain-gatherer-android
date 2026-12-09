using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records every extraction that the gatherer requests and, by default, writes the entry point.
    /// </summary>
    public sealed class StubImageExtractor : IImageExtractor
    {
        private readonly string? entrypointRelativePath;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubImageExtractor"/> class.
        /// </summary>
        /// <param name="entrypointRelativePath">The entry point that each layer writes, or <c>null</c> to write nothing.</param>
        /// <param name="extractedBytes">The byte count that each extraction reports.</param>
        /// <param name="completionSource">The optional signal that is completed after each extraction.</param>
        internal StubImageExtractor(
            string? entrypointRelativePath,
            long extractedBytes,
            TaskCompletionSource<bool>? completionSource)
        {
            this.entrypointRelativePath = entrypointRelativePath;
            ExtractedBytes = extractedBytes;
            CompletionSource = completionSource;
        }

        /// <summary>
        /// Gets the number of extractions that were requested.
        /// </summary>
        internal int ExtractionCount { get; private set; }

        /// <summary>
        /// Gets the byte count that each extraction reports.
        /// </summary>
        internal long ExtractedBytes { get; }

        /// <summary>
        /// Gets the optional signal that is completed after each extraction.
        /// </summary>
        internal TaskCompletionSource<bool>? CompletionSource { get; }

        /// <inheritdoc/>
        public Task<long> ExtractLayerAsync(
            Stream layerStream,
            long compressedSize,
            bool isGzipCompressed,
            string runtimeRoot,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(layerStream);

            cancellationToken.ThrowIfCancellationRequested();
            ExtractionCount++;

            if (entrypointRelativePath is not null)
            {
                string entrypointPath = Path.Combine(runtimeRoot, entrypointRelativePath);

                Directory.CreateDirectory(Path.GetDirectoryName(entrypointPath)!);
                File.WriteAllText(entrypointPath, "binary");
            }

            CompletionSource?.TrySetResult(true);

            return Task.FromResult(ExtractedBytes);
        }
    }
}
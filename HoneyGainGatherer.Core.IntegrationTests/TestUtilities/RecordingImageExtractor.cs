using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records every extraction that the gatherer requests and writes a configurable entry point.
    /// </summary>
    internal sealed class RecordingImageExtractor : IImageExtractor
    {
        private readonly string? entrypointRelativePath;
        private readonly long extractedBytes;
        private readonly TaskCompletionSource<bool>? completionSource;
        private readonly int successfulExtractionsBeforeFailure;
        private readonly Exception? failure;

        /// <summary>
        /// Initialises a new instance of the <see cref="RecordingImageExtractor"/> class.
        /// </summary>
        /// <param name="entrypointRelativePath">The entry point that each layer writes, or <c>null</c> to write nothing.</param>
        /// <param name="extractedBytes">The byte count that each extraction reports.</param>
        /// <param name="completionSource">The optional signal that is completed after each extraction.</param>
        /// <param name="successfulExtractionsBeforeFailure">The number of extractions that succeed before the failure applies.</param>
        /// <param name="failure">The optional exception that later extractions raise.</param>
        public RecordingImageExtractor(
            string? entrypointRelativePath,
            long extractedBytes,
            TaskCompletionSource<bool>? completionSource,
            int successfulExtractionsBeforeFailure,
            Exception? failure)
        {
            this.entrypointRelativePath = entrypointRelativePath;
            this.extractedBytes = extractedBytes;
            this.completionSource = completionSource;
            this.successfulExtractionsBeforeFailure = successfulExtractionsBeforeFailure;
            this.failure = failure;
        }

        /// <summary>
        /// Gets the extractions that were requested, in order.
        /// </summary>
        public List<ImageExtractionCall> Calls { get; } = [];

        /// <summary>
        /// Gets the number of extractions that were requested.
        /// </summary>
        public int ExtractionCount => Calls.Count;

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
            Calls.Add(new ImageExtractionCall(compressedSize, isGzipCompressed, runtimeRoot));

            if (failure is not null && Calls.Count > successfulExtractionsBeforeFailure)
            {
                return Task.FromException<long>(failure);
            }

            if (entrypointRelativePath is not null)
            {
                string entrypointPath = Path.Combine(runtimeRoot, entrypointRelativePath);

                Directory.CreateDirectory(Path.GetDirectoryName(entrypointPath)!);
                File.WriteAllText(entrypointPath, "binary");
            }

            completionSource?.TrySetResult(true);

            return Task.FromResult(extractedBytes);
        }
    }
}
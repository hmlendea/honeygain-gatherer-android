using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides an image extractor that reports a fixed byte count and writes the expected entry point.
    /// </summary>
    internal sealed class RecordingImageExtractor : IImageExtractor
    {
        private readonly long extractedBytes;

        /// <summary>
        /// Initialises a new instance of the <see cref="RecordingImageExtractor"/> class.
        /// </summary>
        /// <param name="extractedBytes">The byte count that every extraction reports.</param>
        public RecordingImageExtractor(long extractedBytes)
        {
            this.extractedBytes = extractedBytes;
        }

        /// <summary>
        /// Gets the number of layers that were extracted.
        /// </summary>
        public int CallCount { get; private set; }

        /// <summary>
        /// Gets the runtime root of the most recent extraction.
        /// </summary>
        public string? LastRuntimeRoot { get; private set; }

        /// <inheritdoc/>
        public Task<long> ExtractLayerAsync(
            Stream layerStream,
            long compressedSize,
            bool isGzipCompressed,
            string runtimeRoot,
            CancellationToken cancellationToken)
        {
            CallCount += 1;
            LastRuntimeRoot = runtimeRoot;

            string appDirectory = Path.Combine(runtimeRoot, "app");
            Directory.CreateDirectory(appDirectory);
            File.WriteAllText(Path.Combine(appDirectory, "honeygain"), "binary");

            return Task.FromResult(extractedBytes);
        }
    }
}

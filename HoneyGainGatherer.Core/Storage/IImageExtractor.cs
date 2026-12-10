using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Extracts a compressed image layer into the runtime root.
    /// </summary>
    public interface IImageExtractor
    {
        /// <summary>
        /// Extracts one layer into the runtime root.
        /// </summary>
        /// <param name="layerStream">The stream over the layer, positioned at its start.</param>
        /// <param name="compressedSize">The size of the layer as stored in the registry, in bytes.</param>
        /// <param name="isGzipCompressed">Whether the layer is compressed with gzip.</param>
        /// <param name="runtimeRoot">The directory that receives the layer contents.</param>
        /// <param name="cancellationToken">The token that cancels the extraction.</param>
        /// <returns>The number of bytes that the layer extracted to.</returns>
        Task<long> ExtractLayerAsync(
            Stream layerStream,
            long compressedSize,
            bool isGzipCompressed,
            string runtimeRoot,
            CancellationToken cancellationToken);
    }
}

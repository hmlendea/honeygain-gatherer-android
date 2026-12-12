using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Provides a registry client that returns prepared values without network access.
    /// </summary>
    internal sealed class StubRegistryClient : IRegistryClient
    {
        private readonly string digest;
        private readonly IReadOnlyList<ImageLayer> layers;

        /// <summary>
        /// Initialises a new instance of the <see cref="StubRegistryClient"/> class.
        /// </summary>
        /// <param name="digest">The digest that the manifest resolution returns.</param>
        /// <param name="layers">The layers that the manifest describes.</param>
        public StubRegistryClient(string digest, IReadOnlyList<ImageLayer> layers)
        {
            this.digest = digest;
            this.layers = layers;
        }

        /// <summary>
        /// Gets the number of layer streams that were opened.
        /// </summary>
        public int OpenLayerCount { get; private set; }

        /// <inheritdoc/>
        public Task<string> RequestAccessTokenAsync(GathererSettings settings, CancellationToken cancellationToken)
            => Task.FromResult("anonymous-token");

        /// <inheritdoc/>
        public Task<ResolvedImageManifest> ResolveManifestAsync(
            GathererSettings settings,
            string accessToken,
            string architecture,
            CancellationToken cancellationToken)
            => Task.FromResult(new ResolvedImageManifest(digest, digest, CreatePayload(), true));

        /// <inheritdoc/>
        public Task<Stream> OpenLayerAsync(
            GathererSettings settings,
            string accessToken,
            string layerDigest,
            CancellationToken cancellationToken)
        {
            OpenLayerCount += 1;

            return Task.FromResult<Stream>(new MemoryStream([1, 2, 3]));
        }

        /// <summary>
        /// Gets the layers that the manifest describes.
        /// </summary>
        public IReadOnlyList<ImageLayer> Layers => layers;

        private string CreatePayload()
        {
            IReadOnlyList<ImageLayer> describedLayers = layers.Count > 0
                ? layers
                : [new ImageLayer { Digest = "sha256:a", MediaType = "application/vnd.oci.image.layer.v1.tar+gzip", Size = 10 }];

            return LayerArchiveFactory.CreatePlatformManifest(
                [.. describedLayers.Select(layer => new LayerDescriptor(layer.Digest, layer.Size))]);
        }
    }
}

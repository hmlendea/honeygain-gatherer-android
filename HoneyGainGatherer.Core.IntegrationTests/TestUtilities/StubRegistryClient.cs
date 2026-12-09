using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Registry;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Serves a scripted registry conversation and records every request it received.
    /// </summary>
    public sealed class StubRegistryClient : IRegistryClient
    {
        /// <summary>
        /// Initialises a new instance of the <see cref="StubRegistryClient"/> class.
        /// </summary>
        /// <param name="token">The token that the token request returns.</param>
        /// <param name="manifest">The manifest that the resolution returns.</param>
        /// <param name="layerBytes">The bytes that each layer stream yields.</param>
        internal StubRegistryClient(string token, ResolvedImageManifest manifest, byte[] layerBytes)
        {
            Token = token;
            Manifest = manifest;
            LayerBytes = layerBytes;
        }

        /// <summary>
        /// Gets the token that the token request returns.
        /// </summary>
        internal string Token { get; }

        /// <summary>
        /// Gets the manifest that the resolution returns.
        /// </summary>
        internal ResolvedImageManifest Manifest { get; }

        /// <summary>
        /// Gets the bytes that each layer stream yields.
        /// </summary>
        internal byte[] LayerBytes { get; }

        /// <summary>
        /// Gets the number of token requests that were received.
        /// </summary>
        internal int TokenRequestCount { get; private set; }

        /// <summary>
        /// Gets the number of manifest resolutions that were received.
        /// </summary>
        internal int ManifestResolutionCount { get; private set; }

        /// <summary>
        /// Gets the number of layer streams that were opened.
        /// </summary>
        internal int LayerOpenCount { get; private set; }

        /// <summary>
        /// Gets or sets an exception that the token request raises instead of returning a token.
        /// </summary>
        internal Exception? TokenFailure { get; set; }

        /// <summary>
        /// Gets or sets an exception that the manifest resolution raises instead of returning a manifest.
        /// </summary>
        internal Exception? ManifestFailure { get; set; }

        /// <summary>
        /// Gets or sets an exception that opening a layer raises instead of returning a stream.
        /// </summary>
        internal Exception? LayerFailure { get; set; }

        /// <summary>
        /// Gets or sets the number of layer operations that succeed before <see cref="LayerFailure"/> applies.
        /// </summary>
        internal int SuccessfulLayerOpensBeforeFailure { get; set; }

        /// <inheritdoc/>
        public Task<string> RequestAccessTokenAsync(GathererSettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            cancellationToken.ThrowIfCancellationRequested();
            TokenRequestCount++;

            if (TokenFailure is not null)
            {
                return Task.FromException<string>(TokenFailure);
            }

            return Task.FromResult(Token);
        }

        /// <inheritdoc/>
        public Task<ResolvedImageManifest> ResolveManifestAsync(
            GathererSettings settings,
            string accessToken,
            string architecture,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            cancellationToken.ThrowIfCancellationRequested();
            ManifestResolutionCount++;

            if (ManifestFailure is not null)
            {
                return Task.FromException<ResolvedImageManifest>(ManifestFailure);
            }

            return Task.FromResult(Manifest);
        }

        /// <inheritdoc/>
        public Task<Stream> OpenLayerAsync(
            GathererSettings settings,
            string accessToken,
            string digest,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            cancellationToken.ThrowIfCancellationRequested();
            LayerOpenCount++;

            if (LayerFailure is not null && LayerOpenCount > SuccessfulLayerOpensBeforeFailure)
            {
                return Task.FromException<Stream>(LayerFailure);
            }

            return Task.FromResult<Stream>(new MemoryStream(LayerBytes));
        }
    }
}
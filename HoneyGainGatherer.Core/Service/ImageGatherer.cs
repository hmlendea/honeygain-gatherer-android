using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Storage;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Downloads the latest HoneyGain image, extracts it, and starts it.
    /// </summary>
    public sealed class ImageGatherer : IImageGatherer
    {
        private readonly RegistryClient registryClient;
        private readonly IImageExtractor extractor;
        private readonly IRuntimeExecutor runtimeExecutor;
        private readonly IGathererLog log;
        private readonly GathererPaths paths;
        private readonly RuntimePlatform platform;
        private readonly TimeSpan startupWindow;

        /// <summary>
        /// Initialises a new instance of the <see cref="ImageGatherer"/> class.
        /// </summary>
        /// <param name="registryClient">The client that reads the registry.</param>
        /// <param name="extractor">The extractor that unpacks the image layers.</param>
        /// <param name="runtimeExecutor">The executor that starts the image.</param>
        /// <param name="log">The log that receives the report of every step.</param>
        /// <param name="paths">The directories in which the image and the logs are stored.</param>
        /// <param name="platform">The platform of the device.</param>
        /// <param name="startupWindow">The time during which an immediate failure of the image is detected.</param>
        public ImageGatherer(
            RegistryClient registryClient,
            IImageExtractor extractor,
            IRuntimeExecutor runtimeExecutor,
            IGathererLog log,
            GathererPaths paths,
            RuntimePlatform platform,
            TimeSpan startupWindow)
        {
            ArgumentNullException.ThrowIfNull(registryClient);
            ArgumentNullException.ThrowIfNull(extractor);
            ArgumentNullException.ThrowIfNull(runtimeExecutor);
            ArgumentNullException.ThrowIfNull(log);
            ArgumentNullException.ThrowIfNull(paths);
            ArgumentNullException.ThrowIfNull(platform);

            this.registryClient = registryClient;
            this.extractor = extractor;
            this.runtimeExecutor = runtimeExecutor;
            this.log = log;
            this.paths = paths;
            this.platform = platform;
            this.startupWindow = startupWindow;
        }

        /// <inheritdoc/>
        public async Task<GathererRunReport> RunAsync(
            GathererSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);

            settings.Validate();
            paths.EnsureCreated();

            log.ReportProgress(
                GathererOperation.ImageResolution,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Resolving {settings.ImageRepository}:{settings.ImageTag} for {platform.CreateLabel()}."),
                null,
                new LogInfo(GathererLogInfoKey.Repository, settings.ImageRepository),
                new LogInfo(GathererLogInfoKey.Tag, settings.ImageTag),
                new LogInfo(GathererLogInfoKey.Platform, platform.CreateLabel()));

            string accessToken = await registryClient
                .RequestAccessTokenAsync(settings, cancellationToken)
                .ConfigureAwait(false);

            ResolvedImageManifest manifest = await registryClient
                .ResolveManifestAsync(settings, accessToken, platform.Architecture, cancellationToken)
                .ConfigureAwait(false);

            log.ReportProgress(
                GathererOperation.ImageResolution,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The latest image digest is {manifest.Digest}."),
                0,
                new LogInfo(GathererLogInfoKey.Digest, manifest.Digest));

            string imageDirectory = paths.GetImageDirectory(platform.CreateLabel(), manifest.Digest);
            string runtimeRoot = GathererPaths.GetRuntimeRoot(imageDirectory);

            bool isUpdate = !File.Exists(Path.Combine(runtimeRoot, RuntimePlanBuilder.Entrypoint));
            long extractedBytes = 0;

            if (isUpdate)
            {
                extractedBytes = await ExtractImageAsync(
                        settings,
                        accessToken,
                        manifest,
                        imageDirectory,
                        runtimeRoot,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                log.ReportProgress(
                    GathererOperation.ImageDownload,
                    "The image of the latest digest is already extracted, so the download was skipped.",
                    1);
            }

            (string message, IRuntimeExecution? execution) = StartImage(settings, runtimeRoot);

            PersistCurrentImage(imageDirectory);
            RemoveSupersededImages(imageDirectory);

            return new GathererRunReport(
                manifest.Digest,
                isUpdate,
                extractedBytes,
                message,
                execution);
        }

        private async Task<long> ExtractImageAsync(
            GathererSettings settings,
            string accessToken,
            ResolvedImageManifest manifest,
            string imageDirectory,
            string runtimeRoot,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<ImageLayer> layers = RegistryClient.ParseLayers(manifest.Payload);

            log.ReportProgress(
                GathererOperation.ImageDownload,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Extracting {layers.Count} layers into the new image directory."),
                0,
                new LogInfo(GathererLogInfoKey.LayerCount, layers.Count));

            Directory.CreateDirectory(imageDirectory);

            long extractedBytes = 0;
            long totalLayerBytes = 0;

            foreach (ImageLayer layer in layers)
            {
                if (LayerMediaTypeExtensions.IsUncompressedTar(layer.MediaType) ||
                    LayerMediaTypeExtensions.IsGzipCompressed(layer.MediaType))
                {
                    totalLayerBytes += layer.Size;
                }
            }

            for (int index = 0; index < layers.Count; index++)
            {
                ImageLayer layer = layers[index];

                cancellationToken.ThrowIfCancellationRequested();

                if (LayerMediaTypeExtensions.IsUncompressedTar(layer.MediaType) ||
                    LayerMediaTypeExtensions.IsGzipCompressed(layer.MediaType))
                {
                    // Run layers - all other media types are skipped.
                }
                else
                {
                    continue;
                }

                long downloadedBefore = extractedBytes;

                log.ReportProgress(
                    GathererOperation.ImageDownload,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Downloading layer {index + 1} of {layers.Count} ({layer.Digest})."),
                    ComputeFraction(downloadedBefore, totalLayerBytes),
                    new LogInfo(GathererLogInfoKey.LayerNumber, index + 1),
                    new LogInfo(GathererLogInfoKey.LayerCount, layers.Count),
                    new LogInfo(GathererLogInfoKey.Reference, layer.Digest));

                await using Stream layerStream = await registryClient
                    .OpenLayerAsync(settings, accessToken, layer.Digest, cancellationToken)
                    .ConfigureAwait(false);

                extractedBytes += await extractor
                    .ExtractLayerAsync(
                        layerStream,
                        layer.Size,
                        LayerMediaTypeExtensions.IsGzipCompressed(layer.MediaType),
                        runtimeRoot,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            log.ReportProgress(
                GathererOperation.ImageDownload,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The image extracted to {extractedBytes} bytes."),
                1,
                new LogInfo(GathererLogInfoKey.ByteCount, extractedBytes));

            return extractedBytes;
        }

        private static double ComputeFraction(long done, long total)
            => total <= 0 ? 0 : Math.Clamp((double)done / total, 0, 1);

        private (string Message, IRuntimeExecution? Execution) StartImage(
            GathererSettings settings,
            string runtimeRoot)
        {
            RuntimeLaunchPlan plan = RuntimePlanBuilder.Build(Path.GetDirectoryName(runtimeRoot)!);

            RuntimePlanBuilder.ApplyCredentials(plan, settings);

            log.ReportProgress(
                GathererOperation.ImageExecution,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Running the image through {runtimeExecutor.Description}."),
                null);

            IRuntimeExecution execution = runtimeExecutor.Start(plan);

            if (execution.WaitForStartup(startupWindow))
            {
                string failure = string.Create(
                    CultureInfo.InvariantCulture,
                    $"The image exited during start-up with code {execution.ExitCode}.");

                log.WriteWarning(GathererOperation.ImageExecution, failure);
                execution.Dispose();

                return (failure, null);
            }

            return ("The image is running.", execution);
        }

        private void PersistCurrentImage(string imageDirectory)
        {
            try
            {
                File.WriteAllText(paths.CurrentImagePointerPath, imageDirectory);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                log.WriteWarning(GathererOperation.ImageRetention, "The active image directory could not be recorded.");
            }
        }

        private void RemoveSupersededImages(string imageDirectory)
        {
            string label = Path.GetFileName(imageDirectory);

            int removed = new LocalImageInventory(paths).RetainOnly(label);

            if (removed <= 0)
            {
                return;
            }

            log.WriteInfo(
                GathererOperation.ImageRetention,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Removed {removed} superseded image version(s), so only the latest one is kept."),
                new LogInfo(GathererLogInfoKey.RemovedCount, removed));
        }
    }
}
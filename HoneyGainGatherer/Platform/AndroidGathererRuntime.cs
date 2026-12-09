using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using Android.App;
using Android.Content;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Registry;
using HoneyGainGatherer.Core.Runtime;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.Storage;

using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;
using NuciWeb.HTTP;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Composes and runs the gatherer on the Android platform.
    /// </summary>
    public sealed class AndroidGathererRuntime : IDisposable
    {
        private static readonly TimeSpan ObservationWindow = TimeSpan.FromSeconds(20);

        private readonly GathererLog log;
        private readonly GathererPaths paths;
        private readonly GathererSettings settings;
        private readonly RuntimePlatform platform;
        private readonly HttpClient httpClient;
        private readonly string baseDirectory;

        private readonly GathererRunCoordinator coordinator = new();

        /// <summary>
        /// Initialises a new instance of the <see cref="AndroidGathererRuntime"/> class.
        /// </summary>
        /// <param name="baseDirectory">The private application directory.</param>
        /// <param name="settings">The effective settings.</param>
        /// <param name="platform">The platform of the device.</param>
        public AndroidGathererRuntime(
            string baseDirectory,
            GathererSettings settings,
            RuntimePlatform platform)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(platform);

            this.settings = settings;
            this.platform = platform;
            this.baseDirectory = baseDirectory;

            paths = new GathererPaths(baseDirectory);

            NuciLoggerSettings loggerSettings = new()
            {
                IsFileOutputEnabled = true,
                IsWriteFailureTolerated = true,
                LogFilePath = Path.Combine(paths.LogsDirectory, "gatherer.log"),
                MaximumRetainedLogFiles = 7,
                MinimumLevel = LogLevel.Info
            };

            NuciLogger loggerInstance = new(loggerSettings);
            loggerInstance.SetSourceContext<AndroidGathererRuntime>();
            log = new GathererLog(loggerInstance);
            log.ProgressChanged += (sender, progress) => GathererProgressState.Set(progress);

            httpClient = HttpClientCreator.Create();
            httpClient.Timeout = TimeSpan.FromMinutes(10);
        }

        /// <summary>
        /// Gets the log that records the progress and the output of the gatherer.
        /// </summary>
        public IGathererLog Log => log;

        /// <summary>
        /// Gets a value indicating whether a run is in progress.
        /// </summary>
        public bool IsRunning => coordinator.IsRunning;

        /// <summary>
        /// Runs the image continuously until cancellation.
        /// </summary>
        /// <param name="cancellationToken">The token that cancels the loop.</param>
        public Task RunContinuouslyAsync(CancellationToken cancellationToken)
        {
            IImageExtractor extractor = new ImageExtractor(
                settings.MaximumExtractedBytes,
                settings.MaximumArchiveEntries);

            IRuntimeExecutor runtimeExecutor = CreateRuntimeExecutor();

            ImageGatherer gatherer = new(
                new RegistryClient(httpClient),
                extractor,
                runtimeExecutor,
                log,
                paths,
                platform,
                startupWindow: TimeSpan.FromSeconds(20));

            BackgroundGatherer background = new(
                gatherer,
                log,
                TimeSpan.FromMinutes(settings.RetryIntervalMinutes));

            return coordinator.RunExclusiveAsync(
                token => background.RunContinuouslyAsync(settings, token),
                cancellationToken);
        }

        /// <summary>
        /// Creates the executor that starts the image through the bundled proot user-space chroot.
        /// </summary>
        /// <returns>The executor that starts the image on this device.</returns>
        private IRuntimeExecutor CreateRuntimeExecutor()
        {
            System.Collections.Generic.IReadOnlyList<string> nameServers = DeviceNameServers.GetAddresses();

            Context context = Application.Context;
            string nativeLibraryDirectory = context.ApplicationInfo?.NativeLibraryDir
                ?? Path.Combine(context.ApplicationInfo?.DataDir ?? baseDirectory, "lib");

            return new ProotRuntimeExecutor(
                new AndroidProcessLauncher(),
                log,
                Path.Combine(nativeLibraryDirectory, "libproot.so"),
                Path.Combine(nativeLibraryDirectory, "libprootloader.so"),
                Path.Combine(baseDirectory, "proot-tmp"),
                nameServers);
        }

        /// <summary>
        /// Records the failure of a run.
        /// </summary>
        /// <param name="exception">The exception that terminated the run.</param>
        public void ReportFailure(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            log.WriteError(GathererOperation.Gatherer, "The gatherer failed.", exception);
            Android.Util.Log.Error(GathererConstants.LogTag, exception.ToString());
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            httpClient.Dispose();
            log.WriteInfo(GathererOperation.Gatherer, "The gatherer stopped.");
        }
    }
}
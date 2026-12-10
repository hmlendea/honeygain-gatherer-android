using System;
using System.Collections.Generic;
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
    public sealed class AndroidGathererRuntime : IAndroidGathererRuntime
    {
        private const int StartupWindowSeconds = 20;

        private readonly GathererLog log;
        private readonly GathererPaths paths;
        private readonly GathererSettings settings;
        private readonly RuntimePlatform platform;
        private readonly HttpClient httpClient;
        private readonly IOrchestratorClient orchestratorClient;
        private readonly string baseDirectory;
        private readonly GathererRunCoordinator coordinator = new();

        /// <summary>
        /// Gets the log that records the progress and the output of the gatherer.
        /// </summary>
        public IGathererLog Log => log;

        /// <summary>
        /// Gets a value indicating whether a run is in progress.
        /// </summary>
        public bool IsRunning => coordinator.IsRunning;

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
            orchestratorClient = new OrchestratorClient(httpClient, log);
        }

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
                startupWindow: TimeSpan.FromSeconds(StartupWindowSeconds));

            BackgroundGatherer background = new(
                gatherer,
                log,
                TimeSpan.FromMinutes(settings.RetryIntervalMinutes));

            return coordinator.RunExclusiveAsync(
                async token =>
                {
                    AccountCredentials account = await orchestratorClient
                        .GetAccountAsync(settings, token)
                        .ConfigureAwait(false);
                    settings.EmailAddress = account.EmailAddress;
                    settings.Password = account.Password;

                    await background.RunContinuouslyAsync(settings, token).ConfigureAwait(false);
                },
                cancellationToken);
        }

        /// <summary>
        /// Creates the executor that starts the image through the bundled proot user-space chroot.
        /// </summary>
        /// <returns>The executor that starts the image on this device.</returns>
        private IRuntimeExecutor CreateRuntimeExecutor()
        {
            IEnumerable<string> nameServers = DeviceNameServers.GetAddresses();

            Context context = Application.Context;
            string nativeLibraryDirectory = GetNativeLibraryDirectory(context, baseDirectory);

            return new ProotRuntimeExecutor(
                new AndroidProcessLauncher(),
                log,
                Path.Combine(nativeLibraryDirectory, "libproot.so"),
                Path.Combine(nativeLibraryDirectory, "libprootloader.so"),
                Path.Combine(baseDirectory, "proot-tmp"),
                nameServers);
        }

        private static string GetNativeLibraryDirectory(Context context, string baseDirectory)
        {
            string? nativeLibraryDirectory = context.ApplicationInfo?.NativeLibraryDir;

            if (nativeLibraryDirectory is not null)
            {
                return nativeLibraryDirectory;
            }

            string? dataDirectory = context.ApplicationInfo?.DataDir;

            if (dataDirectory is null)
            {
                dataDirectory = baseDirectory;
            }

            return Path.Combine(dataDirectory, "lib");
        }

        /// <summary>
        /// Records the failure of a run.
        /// </summary>
        /// <param name="exception">The exception that terminated the run.</param>
        public void ReportFailure(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            log.WriteError(GathererOperation.Gatherer, "The gatherer failed.", exception);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            httpClient.Dispose();
            log.WriteInfo(GathererOperation.Gatherer, "The gatherer stopped.");
        }
    }
}
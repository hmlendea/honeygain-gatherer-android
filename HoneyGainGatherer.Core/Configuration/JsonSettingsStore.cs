using System;
using System.IO;
using System.Text.Json;

namespace HoneyGainGatherer.Core.Configuration
{
    /// <summary>
    /// Persists the settings of the gatherer in a JSON file inside the application directory.
    /// </summary>
    public sealed class JsonSettingsStore : ISettingsStore
    {
        private const string FileName = "gatherer-settings.json";

        private static readonly JsonSerializerOptions readOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly JsonSerializerOptions writeOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly string directory;
        private readonly GathererSettings defaults;

        /// <inheritdoc/>
        public string FilePath => Path.Combine(directory, FileName);

        /// <summary>
        /// Initialises a new instance of the <see cref="JsonSettingsStore"/> class.
        /// </summary>
        /// <param name="directory">The application directory that holds the settings file.</param>
        /// <param name="defaults">The settings that apply when nothing has been persisted.</param>
        public JsonSettingsStore(string directory, GathererSettings defaults)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(directory);
            ArgumentNullException.ThrowIfNull(defaults);

            this.directory = directory;
            this.defaults = defaults;
        }

        /// <inheritdoc/>
        public GathererSettings Load()
        {
            GathererSettings settings = CopyOf(defaults);
            GathererSettings? persisted = TryRead();

            if (persisted is not null)
            {
                Merge(settings, persisted);
            }

            return settings;
        }

        /// <inheritdoc/>
        public void Save(GathererSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            Directory.CreateDirectory(directory);

            string json = JsonSerializer.Serialize(settings, writeOptions);
            string temporaryPath = string.Concat(FilePath, ".tmp");

            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, FilePath, true);
        }

        private static GathererSettings CopyOf(GathererSettings source)
            => new()
            {
                DeviceName = source.DeviceName,
                OrchestratorApiKey = source.OrchestratorApiKey,
                OrchestratorUrl = source.OrchestratorUrl,
                ImageRepository = source.ImageRepository,
                ImageTag = source.ImageTag,
                IsAutoStartEnabled = source.IsAutoStartEnabled,
                IsGatheringEnabled = source.IsGatheringEnabled,
                MaximumArchiveEntries = source.MaximumArchiveEntries,
                MaximumExtractedBytes = source.MaximumExtractedBytes,
                MaximumLogLines = source.MaximumLogLines,
                RegistryAuthenticationHost = source.RegistryAuthenticationHost,
                RegistryHost = source.RegistryHost,
                RegistryServiceName = source.RegistryServiceName,
                RetryIntervalMinutes = source.RetryIntervalMinutes
            };

        private static void Merge(GathererSettings target, GathererSettings source)
        {
            target.DeviceName = source.DeviceName;
            target.OrchestratorApiKey = source.OrchestratorApiKey;
            target.OrchestratorUrl = source.OrchestratorUrl;
            target.IsAutoStartEnabled = source.IsAutoStartEnabled;
            target.IsGatheringEnabled = source.IsGatheringEnabled;
            target.MaximumArchiveEntries = source.MaximumArchiveEntries;
            target.MaximumExtractedBytes = source.MaximumExtractedBytes;
            target.MaximumLogLines = source.MaximumLogLines;
            target.RetryIntervalMinutes = source.RetryIntervalMinutes;

            if (!string.IsNullOrWhiteSpace(source.ImageRepository))
            {
                target.ImageRepository = source.ImageRepository;
            }

            if (!string.IsNullOrWhiteSpace(source.ImageTag))
            {
                target.ImageTag = source.ImageTag;
            }

            if (!string.IsNullOrWhiteSpace(source.RegistryAuthenticationHost))
            {
                target.RegistryAuthenticationHost = source.RegistryAuthenticationHost;
            }

            if (!string.IsNullOrWhiteSpace(source.RegistryHost))
            {
                target.RegistryHost = source.RegistryHost;
            }

            if (!string.IsNullOrWhiteSpace(source.RegistryServiceName))
            {
                target.RegistryServiceName = source.RegistryServiceName;
            }
        }

        private GathererSettings? TryRead()
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(FilePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                return JsonSerializer.Deserialize<GathererSettings>(json, readOptions);
            }
            catch (JsonException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }
    }
}
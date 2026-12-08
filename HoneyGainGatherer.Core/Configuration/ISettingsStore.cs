using System;

namespace HoneyGainGatherer.Core.Configuration
{
    /// <summary>
    /// Loads and persists the settings of the gatherer.
    /// </summary>
    public interface ISettingsStore
    {
        /// <summary>
        /// Gets the path of the persisted settings file.
        /// </summary>
        string FilePath { get; }

        /// <summary>
        /// Loads the persisted settings.
        /// </summary>
        /// <returns>The effective settings.</returns>
        GathererSettings Load();

        /// <summary>
        /// Persists the settings.
        /// </summary>
        /// <param name="settings">The settings to persist.</param>
        void Save(GathererSettings settings);
    }
}
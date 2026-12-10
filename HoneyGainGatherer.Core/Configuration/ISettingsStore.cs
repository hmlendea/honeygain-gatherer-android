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
        public string FilePath { get; }

        /// <summary>
        /// Loads the persisted settings.
        /// </summary>
        /// <returns>The effective settings.</returns>
        public GathererSettings Load();

        /// <summary>
        /// Persists the settings.
        /// </summary>
        /// <param name="settings">The settings to persist.</param>
        public void Save(GathererSettings settings);
    }
}
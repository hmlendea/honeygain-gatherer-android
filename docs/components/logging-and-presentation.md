# Logging and presentation

`GathererLog` adapts NuciLog and publishes progress events. `AndroidGathererRuntime` stores the latest progress in `GathererProgressState`. `GathererLogReader` reads newest-first records and clears current and rotated files. `GathererLogEntry` converts NuciLog field records into a short summary while retaining the raw line. `LogEntryAdapter` renders summaries with the Android log-row layout.

The presentation layer must not transform or display passwords, API keys, or other credentials. Raw-log access should remain limited to the local device owner.

# Repository overview

## Purpose

The repository builds an Android APK that runs the HoneyGain image without Docker. It contains a platform-independent gatherer core, an Android host, and three automated test projects.

## Entry points

- `HoneyGainGatherer/MainActivity.cs` displays status, controls start and stop, requests permissions, and shows recent logs.
- `HoneyGainGatherer/SettingsActivity.cs` edits the device name, orchestrator settings, retry interval, and automatic-start preference.
- `HoneyGainGatherer/Platform/GathererForegroundService.cs` owns the background lifetime.
- `HoneyGainGatherer/BootReceiver.cs` starts the service after boot or application update when configured.
- `HoneyGainGatherer.Core/Service/ImageGatherer.cs` performs one image resolve, extract, and start operation.

## Scope

The application owns registry access, archive extraction, local image retention, process supervision, settings persistence, and Android integration. The extracted HoneyGain program and HoneyGain service remain external dependencies.

## Project map

| Project | Target | Responsibility |
|---|---|---|
| `HoneyGainGatherer.Core` | `net10.0` | Platform-independent gatherer logic. |
| `HoneyGainGatherer` | `net10.0-android` | Android UI, service, process launcher, and native proot libraries. |
| `HoneyGainGatherer.Core.UnitTests` | `net10.0` | Isolated core tests. |
| `HoneyGainGatherer.Core.IntegrationTests` | `net10.0` | File, HTTP, extraction, runtime, and pipeline integration tests. |
| `HoneyGainGatherer.ArchitectureTests` | `net10.0` | Roslyn and ArchUnit.NET repository fitness tests. |

# Testing

## Test projects

- `HoneyGainGatherer.Core.UnitTests` tests settings, registry addressing and parsing, platform mapping, launch plans, extraction bounds, and local image inventory with isolated doubles.
- `HoneyGainGatherer.Core.IntegrationTests` tests file persistence, registry HTTP exchanges, layer extraction, runtime execution, logging, retries, and the end-to-end core pipeline.
- `HoneyGainGatherer.ArchitectureTests` checks project boundaries, naming, formatting, error handling, logging, serialisation, security conventions, and test-source rules with Roslyn and ArchUnit.NET.

## Commands

```bash
dotnet test HoneyGainGatherer.Core.UnitTests/HoneyGainGatherer.Core.UnitTests.csproj
dotnet test HoneyGainGatherer.Core.IntegrationTests/HoneyGainGatherer.Core.IntegrationTests.csproj
dotnet test HoneyGainGatherer.ArchitectureTests/HoneyGainGatherer.ArchitectureTests.csproj
dotnet test HoneyGainGatherer.slnx
```

The Android activities, foreground service, notification permission, battery exemption, APK installation, native proot loading, and device-specific process behaviour require manual validation on a physical or emulated Android device.

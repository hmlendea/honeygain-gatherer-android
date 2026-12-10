# Quick start

## Use the application

1. Install the APK from a GitHub release.
2. Open Settings and provide the device name, orchestrator URL, and orchestrator API key.
3. Enable automatic start if the gatherer should run after boot or application update.
4. Grant notification permission on Android 13 or newer.
5. Request the battery optimisation exemption.
6. Enable the gatherer on the main screen.

The configured orchestrator supplies the HoneyGain e-mail address and password for each run. These values are not stored in `gatherer-settings.json`.

## Build locally

Install the .NET 10 SDK, the Android workload, JDK 17, and Android SDK platform 36. Then run:

```bash
dotnet workload install android
dotnet build HoneyGainGatherer.slnx
dotnet test HoneyGainGatherer.slnx
```

See [build and deployment](./build-and-deployment.md) and [testing](./testing.md) for the separate commands and CI behaviour.

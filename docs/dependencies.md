# Dependencies

## Project dependencies

The Android project references the core project. Test projects reference the core project. The architecture-test project embeds production and test sources so its Roslyn conventions inspect the repository as built.

## Direct packages

| Package | Project | Purpose |
|---|---|---|
| `NuciAPI.Client` 1.2.4 | Core | Account-assignment API requests. |
| `NuciLog.Core` 3.1.2 | Core | Logging abstractions. |
| `NuciLog` 1.2.5 | Android and integration tests | File logger and test logging. |
| `NuciWeb.HTTP` 1.7.2 | Android | Configured HTTP client creation. |
| `Xamarin.AndroidX.Core` 1.15.0.1 | Android | Window insets and Android compatibility helpers. |
| `System.Formats.Tar` | Core framework | OCI layer archive reading. |
| `TngTech.ArchUnitNET.NUnit` 0.13.5 | Architecture tests | Dependency and architecture rules. |
| `Microsoft.CodeAnalysis.CSharp` 5.12.0 | Architecture tests | Source and semantic convention analysis. |
| `NUnit` 5.0.0 | Test projects | Test framework. |
| `Moq` 4.21.0 | Unit tests | Test doubles. |

Native proot libraries are included under `HoneyGainGatherer/Platforms/proot/arm64-v8a` and packaged for the `arm64-v8a` ABI.

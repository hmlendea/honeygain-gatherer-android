# HoneyGain Gatherer Architecture

This document describes the current architecture of HoneyGain Gatherer, an Android application that downloads the latest `honeygain/honeygain` image from Docker Hub, extracts it into a private runtime root, and runs the extracted program directly. It covers the platform-independent gatherer, the Android host, and the boundary between them.

## 📑 Table of Contents

- [Purpose](#purpose)
- [System Context](#system-context)
- [Architectural Style](#architectural-style)
- [Runtime Process](#runtime-process)
- [Components](#components)
- [Architectural Areas](#architectural-areas)
  - [Gatherer Core](#gatherer-core)
  - [Android Host](#android-host)
- [Data Architecture](#data-architecture)
- [Interfaces and Integrations](#interfaces-and-integrations)
- [Key Processes](#key-processes)
  - [Image Resolution and Extraction](#image-resolution-and-extraction)
  - [Image Start](#image-start)
- [Cross-Cutting Concerns](#cross-cutting-concerns)
  - [Security and Privacy](#security-and-privacy)
  - [Error Handling](#error-handling)
  - [Observability](#observability)
  - [Configuration](#configuration)
  - [Concurrency and Resource Use](#concurrency-and-resource-use)
- [Dependency Direction and Rules](#dependency-direction-and-rules)
- [External Dependencies](#external-dependencies)
- [Deployment and Operations](#deployment-and-operations)
- [Compatibility Contracts](#compatibility-contracts)
- [Testing and Verification](#testing-and-verification)
- [Design Constraints](#design-constraints)
- [Extension Points](#extension-points)
  - [Runtime Executor](#runtime-executor)
  - [Settings Store](#settings-store)
- [Source Map](#source-map)
- [Related Documentation](#related-documentation)

## 🎯 Purpose

HoneyGain Gatherer runs the official HoneyGain program on an Android device without Docker, without a container runtime, and without the official application. Its responsibility is to resolve the latest image, to store it privately, to extract it, to start it with the account arguments that the container image documents, and to keep it running with a configurable retry. The document records the boundaries that keep the platform-independent gatherer testable and the Android host thin.

## 🌐 System Context

The application is one process on the device. It exchanges data with the Docker registry over HTTPS, it starts the extracted program as a child process, and it reads its configuration from a JSON file in its own private storage. The image publisher is upstream of the registry and controls the image contents.

```mermaid
graph LR
    Owner[Device owner] -->|enters account details| App[HoneyGain Gatherer]
    App -->|anonymous pull token, manifest, layers| Registry[Docker registry]
    App -->|starts with account arguments| Program[Extracted honeygain program]
    Program -->|account traffic| HoneyGain[HoneyGain service]
    App -->|writes| Settings[(gatherer-settings.json)]
    App -->|appends| Log[(logs/gatherer.log)]
    App -->|extracts| Images[(images/ runtime roots)]
    Publisher[Image publisher] -->|publishes| Registry
```

The principal external boundaries are:
- **Docker registry:** The application requests an anonymous pull token, resolves the platform manifest, and downloads the layers. The registry is owned by the image distributor.
- **Extracted program:** The application starts the program from the extracted file system and forwards its output. The program is owned by its publisher, not by this repository.
- **HoneyGain service:** The extracted program contacts HoneyGain with the account details. The application forwards that traffic but does not inspect it.
- **Device owner:** The owner enters the credentials and controls the device storage.

## 🏗️ Architectural Style

The repository implements a layered style with a strict port and adapter boundary. A platform-independent core holds the registry client, the extractor, the launch planning, the runtime contracts, and the logging, and the Android host supplies the platform-specific adapters: the process launcher, the settings screen, the background service, and the inset handling. The style keeps the core testable on a development machine without an Android runtime.

```mermaid
graph TB
    subgraph Android["HoneyGainGatherer (net10.0-android)"]
        MA[MainActivity]
        SA[SettingsActivity]
        SVC[GathererForegroundService]
        RT[AndroidGathererRuntime]
        PL[AndroidProcessLauncher]
        PP[GathererPlatform]
    end
    subgraph Core["HoneyGainGatherer.Core (net10.0)"]
        IG[ImageGatherer]
        BG[BackgroundGatherer]
        RC[RegistryClient]
        EX[ImageExtractor]
        PB[RuntimePlanBuilder]
        PE[ProotRuntimeExecutor]
        LG[GathererLog]
    end
    SVC --> RT
    RT --> BG
    BG --> IG
    IG --> RC
    IG --> EX
    IG --> PB
    RT --> CE
    RT --> DE
    PL -.implements.-> DE
    PP -.implements.-> IG
```

The principal architecture boundaries are:
- **Core:** Holds the gatherer logic and depends only on the BCL. It must not reference Android types.
- **Platform:** Holds the Android adapters and depends on the core. It supplies the implementations of the core's interfaces at the composition root.
- **Composition root:** `AndroidGathererRuntime` wires the core services with the Android adapters, so no core type resolves a platform dependency.

## 🔄 Runtime Process

The application starts when the owner opens it, or when the boot receiver starts the background service. The service then runs the gatherer continuously until the owner stops it.

```mermaid
flowchart TD
    Start[MainActivity or BootReceiver] --> Service[GathererForegroundService.OnStartCommand]
    Service --> Load[Load settings]
    Load --> Intent{Gathering enabled by the owner?}
    Intent -->|no| Stop[Do not start]
    Intent -->|yes| Runtime[Create AndroidGathererRuntime]
    Runtime --> Loop[BackgroundGatherer.RunContinuouslyAsync]
    Loop --> Account[Retrieve a fresh account from the orchestrator]
    Account --> Gather[ImageGatherer.RunAsync]
    Gather --> Done{Running or failed?}
    Done -->|failed| Delay[Wait for the retry interval]
    Done -->|running| Observe[Wait for the program to exit]
    Observe --> Delay
    Delay -->|owner still enabled| Loop
```

The principal runtime sequence is:
1. The activity or the boot receiver starts `GathererForegroundService`, which loads the settings and refuses to start when the credentials are incomplete or the owner has gathering disabled.
2. The service composes `AndroidGathererRuntime`, which builds the core services and selects the executor, and then enters `BackgroundGatherer.RunContinuouslyAsync`.
3. Each iteration retrieves a fresh account from the orchestrator, resolves the latest digest, extracts it when it is new, starts it, and waits for exit, then waits for the configured retry interval before the next iteration, which continues while the owner keeps gathering enabled.

## 🧩 Components

| Component | Responsibility | Principal Dependencies | Lifetime or Ownership |
|-----------|----------------|------------------------|-----------------------|
| `AndroidGathererRuntime` | Composes the core services with the Android adapters and exposes the continuous run, as `IAndroidGathererRuntime` | `ImageGatherer`, `GathererLog`, `IGathererPaths`, `DeviceNameServers`, `IGathererRunCoordinator` | Owned by the service for the duration of the run |
| `BackgroundGatherer` | Retrieves a fresh account on every attempt, repeats the run, and applies the retry interval | `IImageGatherer`, `IOrchestratorClient`, `IGathererLog` | Created per run |
| `ImageGatherer` | Resolves, extracts, and starts one image | `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, `RuntimePlanBuilder`, `IGathererPaths` | Created per run |
| `RegistryClient` | Speaks the Docker Registry HTTP API v2 | `HttpClient` | Created per run |
| `ImageExtractor` | Unpacks a layer into the runtime root with bounds | `System.Formats.Tar` | Created per run |
| `RuntimePlanBuilder` | Builds the account arguments, the proot arguments, and the resolver configuration | `GathererPaths`, `RuntimePlatform` | Static |
| `ProotRuntimeExecutor` | Starts the image through the bundled proot user-space chroot, which needs no superuser access | `IProcessLauncher`, `IGathererLog` | Created per run |
| `GathererLog` | Appends the activity log to a bounded file | File system | Created per run |
| `GathererRunCoordinator` | Serialises the runs so that only one image runs at a time, as `IGathererRunCoordinator` | Semaphore | Device-scoped |
| `GathererForegroundService` | Starts and stops the continuous run | `IAndroidGathererRuntime`, `ISettingsStore` | Device-scoped |
| `MainActivity` | Shows the state and the activity log, and starts the gatherer | `ISettingsStore`, `IBatteryOptimisationHelper`, `GathererLogReader`, `GathererLogEntry`, `LogEntryAdapter` | Foreground |
| `GathererLogEntry` | Pairs a raw log line with the simplified form that the activity list shows | None | Created per refresh |
| `LogEntryAdapter` | Renders the simplified log entries with alternating row backgrounds | `ArrayAdapter` | Attached to the log list |
| `BatteryOptimisationHelper` | Inspects and requests the battery optimisation exemption, as `IBatteryOptimisationHelper` | `PowerManager` | Foreground |
| `SettingsActivity` | Edits the device name, the account, and the retry interval | `ISettingsStore` | Foreground |

## 🗂️ Architectural Areas

### Gatherer Core

Paths:
- `HoneyGainGatherer.Core/Configuration`
- `HoneyGainGatherer.Core/Logging`
- `HoneyGainGatherer.Core/Processes`
- `HoneyGainGatherer.Core/Registry`
- `HoneyGainGatherer.Core/Runtime`
- `HoneyGainGatherer.Core/Service`
- `HoneyGainGatherer.Core/Storage`

Responsibilities:
- Resolve and download the image.
- Extract the layers with bounded resource use.
- Build and execute the launch plan.
- Load and persist the settings.

Boundary rules:
- The area must not reference Android or any platform API.
- The area depends only on the BCL.
- Every platform interaction crosses one of the interfaces that the area declares.

### Android Host

Paths:
- `HoneyGainGatherer/Platform`
- `HoneyGainGatherer/Resources`

Responsibilities:
- Supply the process launcher, the settings store, and the platform description.
- Provide the screens and the background service.
- Handle the system-bar insets.

Boundary rules:
- The area depends on the core, and the core must not depend on it.
- The area supplies implementations of the core's interfaces only at the composition root.

## 💾 Data Architecture

The application owns three artefacts: the settings file, the extracted images, and the activity log. The settings are the only personal data, and the images are keyed by the platform manifest digest so that an unchanged digest is reused.

```mermaid
flowchart LR
    Registry[Docker registry] -->|manifest| Digest[Platform digest]
    Digest -->|names| Directory[images/linux-ARCH-DIGEST]
    Registry -->|layers| Extract[ImageExtractor]
    Extract -->|files| Root[images/DIGEST/rootfs]
    Settings[gatherer-settings.json] -->|arguments| Launch[RuntimePlanBuilder]
    Root --> Launch
    Launch -->|child process| Program[Extracted program]
    Program -->|output| Log[logs/gatherer.log]
    Digest -->|recorded in| Pointer[images/current-image]
```

| Data or Store | Owner | Representation and Storage | Lifecycle or Consistency |
|---------------|-------|----------------------------|--------------------------|
| `GathererSettings` | `JsonSettingsStore` | A camelCase JSON file in the private `files` directory | Written atomically through a temporary file; read on every run |
| Extracted image | `HoneyGainGatherer.Core/Storage` | Decompressed file tree under `images/ARCH-DIGEST/rootfs` | Created once per digest and reused while the digest is unchanged |
| Current image pointer | `ImageGatherer` | A text file that holds the active image directory | Overwritten after each successful start |
| Activity log | `GathererLog` | An append-only `logs/gatherer.log`, rotated at one megabyte | Appended per line; a failed append is ignored |

## 🔌 Interfaces and Integrations

| Interface or Integration | Direction | Contract | Owner | Failure Semantics |
|--------------------------|-----------|----------|-------|-------------------|
| Docker Registry HTTP API v2 | Outbound | HTTPS: token request, manifest request with the tag and platform accept headers, blob stream per digest | `RegistryClient` | A non-success status raises an exception, which the run reports and the background loop retries |
| Extracted program | Outbound | A child process started through the chroot or proot, with quoted account arguments | `IRuntimeExecutor` | A start-up failure is logged and retried after the interval |
| Device root shell (`su`) | Outbound | `su -c <command>`, used only for the chroot mode | `AndroidProcessLauncher` | A missing or denied shell selects the proot mode instead |
| Settings file | Bidirectional | A camelCase JSON document | `ISettingsStore` | A malformed file is ignored and the defaults apply |
| Activity log | Outbound | Line-oriented text | `IGathererLog` | Write failures are ignored so that logging never interrupts a run |
| Image extraction | Inbound | A layer stream plus its declared size | `IImageExtractor` | A bound violation aborts the extraction and leaves the previous image intact |
| Registry access | Outbound | `IRegistryClient`: a token, a resolved manifest, and a layer stream | `IRegistryClient` | A non-success status raises an exception |
| Gatherer run | Inbound | `IImageGatherer.RunAsync` and `IBackgroundGatherer.RunContinuouslyAsync` | `IImageGatherer`, `IBackgroundGatherer` | A failure is reported and retried after the interval |
| Directory layout | Inbound | `IGathererPaths`: the image, log, and pointer locations | `IGathererPaths` | A missing directory is created on demand |
| Local image inventory | Inbound | `ILocalImageInventory`: the listing, resolution, retention, and removal of stored images | `ILocalImageInventory` | A failed removal reports without interrupting the run |

## 🔀 Key Processes

### Image Resolution and Extraction

```mermaid
sequenceDiagram
    participant G as ImageGatherer
    participant R as RegistryClient
    participant E as ImageExtractor
    participant F as FileSystem
    G->>R: RequestAccessTokenAsync
    R-->>G: Anonymous token
    G->>R: ResolveManifestAsync(architecture)
    R-->>G: Platform manifest and digest
    G->>F: Image already extracted?
    alt New digest
        G->>R: OpenLayerAsync per layer
        R-->>G: Layer stream
        G->>E: ExtractLayerAsync
        E->>F: Files under the runtime root
    end
    G->>F: Write the current image pointer
```

The order matters: the digest is resolved before the file system is inspected, so an unchanged digest skips the download, and the extraction writes into a directory named after the digest, so a partial extraction of a new digest never damages the previous one.

### Image Start

```mermaid
sequenceDiagram
    participant G as ImageGatherer
    participant P as RuntimePlanBuilder
    participant X as IRuntimeExecutor
    participant C as Child process
    G->>P: Build(image directory, platform)
    P-->>G: Entry point, loader, library path
    G->>P: BuildProotArguments and WriteResolverConfig
    P-->>G: Account arguments and environment
    G->>X: Start(plan)
    X->>C: Spawn with arguments
    G->>C: WaitForStartup(20 seconds)
    alt Exited during start-up
        G->>G: Log the exit code and retry
    else Running
        G->>C: Observe until exit
    end
```

## 🧵 Cross-Cutting Concerns

### Security and Privacy

The trust boundary runs between the device and the Docker registry, and between the device and HoneyGain. The application downloads over HTTPS only, bounds the manifest size, the extracted size, the entry count, and the compression ratio, canonicalises every archive entry against the runtime root, and rejects absolute `..` traversal. The credentials live in the private file storage and are passed to the program as arguments and environment variables; they are never written to the activity log. The image runs through proot, a user-space chroot, so superuser access is never required.

### Error Handling

Failures originate in the network, in the account retrieval, in the archive, in the process launch, and in the program itself. A network or orchestrator failure raises an exception that the background loop reports and retries after the interval, so a transient outage does not terminate the application; every attempt retrieves a fresh account. An archive violation raises an exception that aborts the extraction, which leaves the previous image intact. A program that exits during the start-up window is reported with its exit code and retried; a program that exits later is restarted after the interval. A cancellation request ends the loop cleanly.

### Observability

The application emits one signal: the activity log. `GathererLog` appends each line to `logs/gatherer.log`, rotates the file at one megabyte, and `GathererLogReader` reads the most recent lines for the main screen. The log records the resolved digest, the per-layer progress, the extracted size, the selected execution mode, and the output of the program. It never records the credentials or the device name.

### Configuration

| Configuration Area | Source | Responsibility | Supersede or Secret Policy |
|--------------------|--------|----------------|---------------------------|
| Account and device | `gatherer-settings.json` | The e-mail address, the password, and the device name that the program receives | Entered by the owner; never logged |
| Registry endpoints | `gatherer-settings.json` | The registry host, the authentication host, the service name, the repository, and the tag | Defaults are compiled in and can be overridden |
| Scheduling | `gatherer-settings.json` | The retry interval, the automatic-start preference, and the owner's gathering intent | Entered by the owner; the gathering intent is written only by the main-screen toggle |
| Extraction bounds | `gatherer-settings.json` | The largest extracted size, the largest entry count, and the retained log lines | Defaults are compiled in |

### Concurrency and Resource Use

One image runs at a time. `GathererRunCoordinator` holds a single-entry semaphore around the continuous run, so a second start request joins the running loop instead of starting a duplicate. The process output arrives on pool threads and is serialised by a lock in `GathererLog`. The extractor runs on a pool thread because the tar reader is synchronous. The download stream is held open only for the duration of one layer.

## 🧭 Dependency Direction and Rules

The core is the stable centre, and the platform depends on it. Interfaces declare what the core needs, and the platform supplies the implementations at the composition root.

```mermaid
graph LR
    Platform[HoneyGainGatherer] --> Core[HoneyGainGatherer.Core]
    Platform --> CoreInterfaces[Core interfaces]
    CoreInterfaces -.implemented by.-> Platform
    Core --> BCL[.NET Base Class Library]
```

The principal dependency rules are:
- `HoneyGainGatherer.Core` must not reference `HoneyGainGatherer`, Android, or any platform API.
- `HoneyGainGatherer` may reference `HoneyGainGatherer.Core` and AndroidX.
- A core service receives its platform dependency only through a constructor interface, never by resolving a platform type.

## 📦 External Dependencies

| Dependency | Responsibility | Integration Boundary | Architectural Consequence |
|------------|----------------|----------------------|--------------------------|
| `NuciAPI.Client` | Sends typed orchestrator requests and receives typed responses | `OrchestratorClient` | Keeps API request metadata and bearer authentication consistent |
| `NuciWeb.HTTP` | Creates the configured `HttpClient` | `AndroidGathererRuntime` | Supplies the shared HTTP client; the registry and orchestrator clients depend on the abstraction, not on the package |
| `Xamarin.AndroidX.Core` | Supplies the compat window-insets and permission helpers | `SystemBarPadding`, `MainActivity` | Keeps the inset handling consistent with the reference Android projects |
| `System.Formats.Tar` | Reads the layer archives | `ImageExtractor` | Avoids a third-party archive dependency |
| Docker Registry HTTP API v2 | Supplies the manifests and the layers | `RegistryClient` | The protocol is implemented directly because no container runtime exists on the device |

## 🚀 Deployment and Operations

The application ships as a single APK that the owner installs, and it runs as a device process with a background service.

| Concern | Current Design | Architectural Consequence |
|---------|----------------|---------------------------|
| Process topology | One application process plus the child process of the extracted program | The program is supervised by the application, and the retry policy lives in the application |
| Persistent state | The settings file, the image directory, and the activity log inside the private storage | Clearing the application data resets the application |
| Install artefacts | An APK built with the release configuration | The default assembly-store packaging does not start on some devices, so assemblies are embedded and JNI marshal methods are disabled |
| Start-up | On demand, on boot when the option is enabled, and after an update | Requires the boot-completed permission for the automatic start |
| Resources | A single background loop and a bounded download | A device without superuser access uses proot, a user-space chroot with a small syscall overhead |

## 🛡️ Compatibility Contracts

| Contract | Owner | Invariant | Verification | Change Policy |
|----------|-------|-----------|--------------|---------------|
| `gatherer-settings.json` shape | `JsonSettingsStore` | camelCase keys, with `deviceName`, `emailAddress`, `password`, `retryIntervalMinutes`, `isGatheringEnabled`, and the registry keys | Round-trip and partial-file unit tests | A rename requires a migration, because the persisted file is user data |
| Container invocation | `RuntimePlanBuilder` | `tou-accept -email <address> -pass <password> -device <name>`, matching the published image | Unit tests that assert the exact argument order | A change follows a change in the published image |
| Platform digest directory name | `GathererPaths` | `linux-<architecture>-<digest>` | Unit tests | A change invalidates the stored images, which are then re-downloaded |

## ✅ Testing and Verification

`HoneyGainGatherer.Core.UnitTests` verifies the platform-independent core: the settings round trip, the registry addressing, the manifest parsing, the extraction bounds and traversal rejection, the platform mapping, the launch plan, and the account arguments. The Android host is verified manually on a physical device, because the packaging and the insets are platform behaviour.

Execute the principal automated verification with:

```bash
dotnet test HoneyGainGatherer.Core.UnitTests/HoneyGainGatherer.Core.UnitTests.csproj
```

## ⚠️ Design Constraints

- **glibc runtime:** The extracted program depends on the C library of the image, so Android cannot load it directly against its own C library; the application therefore runs the program inside a chroot when superuser access is available, or through the bundled proot user-space chroot otherwise.
- **No container runtime:** Docker and containerd cannot run on the device, so the registry protocol and the layer extraction are implemented directly.
- **Packaging:** The default assembly-store packaging does not start on some devices, so the project embeds assemblies and disables JNI marshal methods, which increases the APK size.
- **Platform coupling:** The Android host cannot be unit tested without a device, so the platform-independent core carries every testable behaviour.

## 🔧 Extension Points

### Runtime Executor

1. Implement `IRuntimeExecutor` for a new execution strategy.
2. Select the implementation in `AndroidGathererRuntime`, which is the composition root.
3. Add unit tests that preserve the launch-plan contract.

A new executor must keep the launch plan contract: it receives a `RuntimeLaunchPlan` and returns an `IRuntimeExecution` that reports the output and the exit code.

### Settings Store

1. Implement `ISettingsStore` for a different persistence medium.
2. Supply it from `GathererPlatform`, which is the platform composition point.
3. Preserve the `gatherer-settings.json` contract when the medium is still a file.

## 🗺️ Source Map

| Area | Path |
|------|------|
| Gatherer core | `HoneyGainGatherer.Core` |
| Android host | `HoneyGainGatherer` |
| Unit tests | `HoneyGainGatherer.Core.UnitTests` |
| Continuous integration | `.github/workflows` |

## 📚 Related Documentation

- [README.md](./README.md)
- [SECURITY.md](./SECURITY.md)
- [PRIVACY.md](./PRIVACY.md)
- [ROADMAP.md](./ROADMAP.md)
- [CONTRIBUTING.md](./CONTRIBUTING.md)
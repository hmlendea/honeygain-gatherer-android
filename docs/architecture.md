# Architecture

This document complements the root [architecture document](../ARCHITECTURE.md) with implementation-oriented navigation.

## Boundary

`HoneyGainGatherer.Core` depends on the base class library and declares interfaces for settings, registry access, extraction, process launching, runtime execution, and logging. `HoneyGainGatherer` supplies Android implementations and composes the graph in `HoneyGainGatherer.Platform.AndroidGathererRuntime`.

```text
Android activities and service
        |
        v
AndroidGathererRuntime
        |
        v
BackgroundGatherer -> ImageGatherer -> RegistryClient
                         |              |
                         v              v
                   ImageExtractor   Docker Registry
                         |
                         v
                   ProotRuntimeExecutor -> AndroidProcessLauncher
```

## Composition

`AndroidGathererRuntime` creates the HTTP client, `OrchestratorClient`, `RegistryClient`, `ImageExtractor`, `ProotRuntimeExecutor`, `ImageGatherer`, and `BackgroundGatherer`. The service owns the runtime until cancellation or an unrecoverable exception, and re-creates it while the owner's gathering intent remains enabled.

## Ownership

- Activities own user interaction and never perform the continuous loop themselves.
- The foreground service owns cancellation and the runtime lifetime.
- The core owns image and process semantics, but not Android APIs.
- `GathererRunCoordinator` serialises starts within one application process.

## Extension points

Implement `ISettingsStore`, `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, or `IProcessLauncher` at a composition boundary. Preserve the contracts in [invariants](./invariants.md) and add unit or integration coverage before changing the Android host.

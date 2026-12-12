# Startup and execution

1. `MainActivity`, `BootReceiver`, or an explicit service action requests the foreground service.
2. The service loads `gatherer-settings.json` and refuses incomplete settings.
3. `AndroidGathererRuntime` creates logging, HTTP, orchestrator, registry, extractor, runtime, and background services.
4. The orchestrator returns account credentials for the configured device.
5. `BackgroundGatherer` calls `ImageGatherer` repeatedly, retrieving a fresh account before each attempt.
6. The image is resolved, extracted if necessary, launched through proot, and supervised.
7. Progress and child output reach the file log and the main-screen reader.
8. Cancellation disposes the runtime and clears progress state.

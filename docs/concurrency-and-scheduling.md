# Concurrency and scheduling

The foreground service creates one runtime and starts `RunContinuouslyAsync`. `GathererRunCoordinator` uses a single-entry semaphore so repeated start requests cannot create concurrent gatherers.

`BackgroundGatherer` retrieves a fresh account from the orchestrator, performs one image run, waits for the child process termination event, and delays for the configured retry interval before starting again. It catches a failed retrieval or run, logs it, and schedules the next attempt instead of ending the loop, so the retry continues until gathering succeeds or the owner turns gathering off. Both the delay and the core operations observe cancellation.

`GathererForegroundService` loads the settings before each runtime, stops when the owner's gathering intent is disabled, and re-runs the runtime after any unexpected end. The foreground service finishes a run against the token source it started with and clears the shared source only when it still owns it, so a rapid stop and start is not cancelled by the loop that is ending.

Registry downloads are asynchronous and stream each layer. Tar extraction runs through a task because `TarReader` is synchronous. Process output is raised from process callbacks and forwarded to the logger. Shared progress state is protected by a lock; logging implementations must remain safe for concurrent output lines.

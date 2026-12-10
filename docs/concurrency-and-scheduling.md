# Concurrency and scheduling

The foreground service creates one runtime and starts `RunContinuouslyAsync`. `GathererRunCoordinator` uses a single-entry semaphore so repeated start requests cannot create concurrent gatherers.

`BackgroundGatherer` performs one image run, waits for the child process termination event, and delays for the configured retry interval before starting again. Both the delay and the core operations observe cancellation.

Registry downloads are asynchronous and stream each layer. Tar extraction runs through a task because `TarReader` is synchronous. Process output is raised from process callbacks and forwarded to the logger. Shared progress state is protected by a lock; logging implementations must remain safe for concurrent output lines.

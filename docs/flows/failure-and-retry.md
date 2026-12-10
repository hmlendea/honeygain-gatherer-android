# Failure and retry

A registry, orchestrator, manifest, extraction, or startup failure produces a log entry and a failed run report. `BackgroundGatherer` waits for `retryIntervalMinutes` and tries again. A running image is monitored until it exits; its exit code is logged and the same retry delay applies.

Cancellation is distinct from failure. It interrupts network and extraction operations, ends delay and process waits, disposes the runtime, and does not create an additional failure report.

A failed new extraction remains isolated in its digest directory. The previous active image is not removed until the new image has been successfully prepared.

# Failure and retry

A registry, orchestrator, manifest, extraction, or startup failure produces a log entry and a failed run report. `BackgroundGatherer` waits for `retryIntervalMinutes` and tries again. A running image is monitored until it exits; its exit code is logged and the same retry delay applies.

The retry is continuous and unconditional. A failure never ends the loop, and it never changes the owner's gathering intent: when the persisted intent is enabled, the loop retries until gathering succeeds or the owner turns gathering off. Every attempt begins by retrieving a fresh account from the orchestrator, so an orchestrator failure is retried by the same loop and a retried run never reuses the account of the previous attempt. `GathererForegroundService` re-runs the runtime after any unexpected end while the intent remains enabled.

Cancellation is distinct from failure. It interrupts network and extraction operations, ends delay and process waits, disposes the runtime, and does not create an additional failure report.

A failed new extraction remains isolated in its digest directory. The previous active image is not removed until the new image has been successfully prepared.

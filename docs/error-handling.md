# Error handling

## Configuration

Malformed or unreadable settings JSON is ignored and defaults are returned. Invalid values are rejected by `GathererSettings.Validate`. The Android service does not start when the required device, orchestrator URL, or API key is absent.

## Network

Non-success registry responses raise from `HttpClient`. Missing tokens, invalid manifests, missing layers, and unsupported architectures raise explicit `InvalidOperationException` or `PlatformNotSupportedException` failures. The background loop logs the failure and retries after `retryIntervalMinutes`.

## Extraction

Archive traversal, excessive entry counts, excessive extracted bytes, and excessive compression ratios abort the current extraction. The digest-specific directory prevents an incomplete new image from replacing the previous image.

## Process execution

A missing entry point prevents launch. A process that exits during the startup window is reported as a failed start. A process that exits after startup is disposed and restarted after the retry interval. Cancellation terminates the wait and exits the loop.

## Logging and cleanup

File-system failures while writing logs, reading recent logs, clearing logs, or removing old images are tolerated or reported without taking down the main run. Disposals terminate child processes and release the HTTP client.

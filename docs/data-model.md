# Data model

## Settings

`GathererSettings` separates persisted configuration from runtime account credentials. `JsonSettingsStore` uses camelCase JSON and case-insensitive reads. `isGatheringEnabled` is the owner's gathering intent: the main-screen toggle is its only writer, and the service reads it to decide whether to keep retrying.

## Image state

An image is identified by a filesystem label such as `linux-arm64-<digest-without-prefix>`. Its runtime root is the `rootfs` child directory. `current-image` records the active image directory. `LocalImageInventory` reports label, derived digest, completeness, active status, and byte size.

The effective image selection prefers the pointer target, then the newest complete image, then the newest image of any completeness.

## Logs

`NuciLog` writes line-oriented records to `logs/gatherer.log` and retains rotated files. `GathererLogReader` returns the newest configured number of non-empty lines. `GathererLogEntry` preserves the raw record for inspection and derives a short timestamp/message summary for the list view.

## Runtime contract

`RuntimeLaunchPlan` carries the extracted runtime root, ordered executable arguments, and environment variables. `RuntimePlanBuilder` applies the account values to both the command line and `EMAIL`, `PASSWORD`, and `DEVICE_NAME`.

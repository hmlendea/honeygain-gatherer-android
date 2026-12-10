# Change guide

## Core behaviour

Change `HoneyGainGatherer.Core` first. Preserve interface contracts, add focused unit coverage, and add integration coverage when file, HTTP, process, or archive behaviour changes.

## Android behaviour

Use `AndroidGathererRuntime` as the composition root. Keep Android types out of core classes. Changes to the service, boot receiver, permissions, layouts, or native libraries require device validation.

## Registry or image format

Update registry models, address construction, extraction, runtime planning, and tests together. Preserve platform selection, digest identity, and archive bounds.

## Settings

When adding or renaming persisted keys, update `GathererSettings`, `JsonSettingsStore` copying/merging, settings UI, resource strings, tests, README configuration, and this documentation. Treat the JSON shape as user data.

## Logging

Add new operations or fields through the core logging types, avoid sensitive values, and verify both file output and main-screen summaries.

## Documentation

Update the affected flow, component, invariant, and root-document links. Run the full test suite and inspect the generated APK when Android behaviour changes.

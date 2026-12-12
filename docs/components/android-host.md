# Android host

`MainActivity` controls the service, displays status, requests notification permission, opens Settings, requests battery exemption, renders logs, and owns the gathering toggle that records the owner's persisted intent. `SettingsActivity` edits persisted configuration. `GathererForegroundService` owns the cancellation source and the runtime lifetime, retries while the owner's intent is enabled, and never changes that intent. `BootReceiver` handles supported system start events and resumes gathering only while the owner keeps it enabled.

`GathererPlatform` creates the settings store and maps Android architecture names to registry platforms. `DeviceNameServers` supplies guest DNS values. `SystemBarPadding` applies system-bar and IME insets. Android resources define layouts, strings, themes, colours, and locale configuration; the `values-night` resources follow the device system theme with dark colours and system-bar icon contrast.

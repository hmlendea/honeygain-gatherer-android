# Android host

`MainActivity` controls the service, displays status, requests notification permission, opens Settings, requests battery exemption, and renders logs. `SettingsActivity` edits persisted configuration. `GathererForegroundService` owns the cancellation source and runtime lifetime. `BootReceiver` handles supported system start events.

`GathererPlatform` creates the settings store and maps Android architecture names to registry platforms. `DeviceNameServers` supplies guest DNS values. `SystemBarPadding` applies system-bar and IME insets. Android resources define layouts, strings, themes, colours, and locale configuration; the `values-night` resources follow the device system theme with dark colours and system-bar icon contrast.

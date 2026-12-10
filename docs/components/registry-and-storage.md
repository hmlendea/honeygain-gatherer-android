# Registry and storage

`RegistryAddressFactory` builds HTTPS token, manifest, and blob addresses. `RegistryClient` parses manifest lists, matches Linux architecture, streams layers, and bounds manifest payloads.

`ImageExtractor` reads tar or gzip layers and rejects traversal and resource abuse. `LocalImageInventory` lists digest-labelled directories, resolves the effective image, and retains only the selected version. `GathererPaths` centralises private storage paths. `JsonSettingsStore` provides defaulted camelCase settings persistence.

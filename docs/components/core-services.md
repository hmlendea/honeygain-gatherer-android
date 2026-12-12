# Core services

`OrchestratorClient` obtains account credentials for the configured device using the configured API endpoint and bearer key. `ImageGatherer` then obtains a registry token, resolves the platform manifest, downloads and extracts missing layers, starts the image, records the active image, and prunes older images. `BackgroundGatherer` repeats this operation, retrieves a fresh account from the orchestrator on every attempt, and supervises the running execution.

The services communicate through `IOrchestratorClient`, `IRegistryClient`, `IImageExtractor`, `IRuntimeExecutor`, `IGathererLog`, and `IGathererPaths`. This makes network, archive, process, and filesystem behaviour replaceable in tests.

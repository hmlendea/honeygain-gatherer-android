# Ambiguities and open questions

- The Android manifest declares boot-related permissions, while the exact receiver filter and update-start behaviour should be verified against the current `BootReceiver` implementation before changing release documentation.
- Native proot binaries are currently packaged for `arm64-v8a`; the core maps additional registry architectures, but Android packaging support for those ABIs is not established by the project files.
- The root README describes direct account entry in Settings, while the current core settings model retrieves e-mail and password from the orchestrator at run time. The README and user-facing resources should be reconciled in a separate change.
- The root architecture document contains historical references to optional chroot execution; current composition uses `ProotRuntimeExecutor`. Treat source code as authoritative when these descriptions diverge.
- No public HTTP controller API is present, so `docs/api-reference/` is intentionally not generated.

# Security model

This document complements the root [security policy](../SECURITY.md).

## Trust boundaries

The application trusts Android private storage and its own packaged proot libraries. It receives untrusted manifests and tar layers from the registry, and it launches the extracted image as a child process. The extracted program is an external publisher-controlled component.

## Mitigations

- Registry communication uses HTTPS and bearer tokens.
- Manifest payloads are bounded.
- Archive paths are canonicalised and checked against the runtime root.
- Extraction limits total bytes, entries, and compression ratio.
- Relative symbolic links are checked against the root; absolute guest links are retained for the guest root.
- The application does not require superuser access; proot provides the user-space chroot.
- Settings and image files reside in private application storage.
- The Android manifest disables cleartext traffic.
- Child-process output is logged, but passwords and API keys must not be emitted.

See `ImageExtractor`, `RegistryClient`, `RuntimePlanBuilder`, and `ProotRuntimeExecutor` before changing the corresponding boundary.

## Automated scanning

The `security.yml` workflow checks for vulnerable packages and runs CodeQL analysis on pushes, pull requests, and a weekly schedule, publishing results to GitHub code scanning. See the root [security policy](../SECURITY.md) for the full statement.

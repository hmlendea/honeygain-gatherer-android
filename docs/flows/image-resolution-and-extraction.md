# Image resolution and extraction

1. `RegistryClient.RequestAccessTokenAsync` obtains an anonymous pull token.
2. `ResolveManifestAsync` requests the configured tag and selects the Linux manifest matching `arm64`, `arm`, or `amd64`.
3. The platform digest becomes the image directory identity.
4. If the digest directory is incomplete or absent, each supported tar or gzip layer is streamed and extracted.
5. `ImageExtractor` checks entry count, extracted bytes, compression ratio, and path containment for every layer.
6. `RuntimePlanBuilder` verifies `app/honeygain`, writes guest DNS configuration, and applies the launch contract.
7. Successful execution records the active pointer and removes superseded image directories.

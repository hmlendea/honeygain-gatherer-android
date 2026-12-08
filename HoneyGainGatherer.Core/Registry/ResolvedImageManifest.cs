using System;

namespace HoneyGainGatherer.Core.Registry
{
    /// <summary>
    /// Describes the manifest that was resolved for the current platform.
    /// </summary>
    /// <param name="Reference">The reference that identifies the manifest, such as a tag or a digest.</param>
    /// <param name="Digest">The digest of the manifest.</param>
    /// <param name="Payload">The JSON payload of the manifest.</param>
    /// <param name="IsPlatformSpecific">Whether the payload describes one platform rather than a list of platforms.</param>
    public sealed record ResolvedImageManifest(
        string Reference,
        string Digest,
        string Payload,
        bool IsPlatformSpecific);
}
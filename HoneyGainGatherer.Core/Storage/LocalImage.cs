using System;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Describes one image version that is stored on the device.
    /// </summary>
    /// <param name="Label">The name of the stored image, which encodes the platform and the digest.</param>
    /// <param name="Digest">The digest of the platform manifest, or the label when it cannot be derived.</param>
    /// <param name="IsComplete">Whether the runtime root holds the entry point of the image.</param>
    /// <param name="IsActive">Whether the image is the one that the previous run activated.</param>
    /// <param name="SizeInBytes">The size that the stored files occupy.</param>
    public sealed record LocalImage(
        string Label,
        string Digest,
        bool IsComplete,
        bool IsActive,
        long SizeInBytes);
}
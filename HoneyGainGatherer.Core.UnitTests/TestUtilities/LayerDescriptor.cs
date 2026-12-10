namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Describes one layer that a synthetic platform manifest contains.
    /// </summary>
    /// <param name="Digest">The digest of the layer.</param>
    /// <param name="Size">The compressed size of the layer, in bytes.</param>
    public sealed record LayerDescriptor(string Digest, long Size);
}

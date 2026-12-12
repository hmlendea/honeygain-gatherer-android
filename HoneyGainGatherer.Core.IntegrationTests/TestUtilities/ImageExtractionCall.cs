namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records one extraction that the gatherer requested.
    /// </summary>
    /// <param name="CompressedSize">The compressed size that was reported for the layer.</param>
    /// <param name="IsGzipCompressed">Whether the layer was flagged as gzip-compressed.</param>
    /// <param name="RuntimeRoot">The runtime root that received the layer.</param>
    internal sealed record ImageExtractionCall(
        long CompressedSize,
        bool IsGzipCompressed,
        string RuntimeRoot);
}
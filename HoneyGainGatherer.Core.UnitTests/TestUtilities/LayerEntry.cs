namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Describes one file that a synthetic layer archive contains.
    /// </summary>
    /// <param name="Name">The entry name inside the archive.</param>
    /// <param name="Content">The text content of the entry.</param>
    public sealed record LayerEntry(string Name, string Content);
}

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records one HTTP request that the registry handler received.
    /// </summary>
    /// <param name="Method">The HTTP method.</param>
    /// <param name="PathAndQuery">The request target.</param>
    /// <param name="Authorization">The authorization header, when present.</param>
    /// <param name="Accept">The accept header, when present.</param>
    public sealed record HttpRequestSnapshot(
        string Method,
        string PathAndQuery,
        string? Authorization,
        string? Accept);
}
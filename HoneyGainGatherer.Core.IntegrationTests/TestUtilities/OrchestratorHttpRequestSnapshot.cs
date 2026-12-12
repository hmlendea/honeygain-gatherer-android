namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records one HTTP request that the orchestrator handler received.
    /// </summary>
    /// <param name="Method">The HTTP method.</param>
    /// <param name="Host">The host of the request target.</param>
    /// <param name="PathAndQuery">The request target, including the query string.</param>
    /// <param name="Authorisation">The authorization header, when present.</param>
    /// <param name="ClientId">The client identifier header, when present.</param>
    /// <param name="RequestId">The request identifier header, when present.</param>
    /// <param name="Timestamp">The timestamp header, when present.</param>
    internal sealed record OrchestratorHttpRequestSnapshot(
        string Method,
        string Host,
        string PathAndQuery,
        string? Authorisation,
        string? ClientId,
        string? RequestId,
        string? Timestamp);
}
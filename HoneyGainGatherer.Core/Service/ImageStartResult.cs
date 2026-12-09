using System;

using HoneyGainGatherer.Core.Runtime;

namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Describes the outcome of starting the extracted image.
    /// </summary>
    /// <param name="Message">A human-readable description of the outcome.</param>
    /// <param name="Execution">The running image, or <c>null</c> when start-up failed.</param>
    public sealed record ImageStartResult(string Message, IRuntimeExecution? Execution);
}

using System;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Describes the progress of the running gatherer.
    /// </summary>
    /// <param name="Message">A human-readable description of the current step.</param>
    /// <param name="Fraction">The completion fraction, or <c>null</c> when the step is indeterminate.</param>
    public sealed record GathererProgress(string Message, double? Fraction);
}
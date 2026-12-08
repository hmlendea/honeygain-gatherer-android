using System;

namespace HoneyGainGatherer.Core.Logging
{
    /// <summary>
    /// Describes one line of the gatherer log.
    /// </summary>
    /// <param name="Timestamp">The moment at which the line was produced.</param>
    /// <param name="Level">The severity of the line.</param>
    /// <param name="Message">The text of the line.</param>
    public sealed record GathererLogEntry(DateTimeOffset Timestamp, GathererLogLevel Level, string Message)
    {
        /// <summary>
        /// Formats the entry for display.
        /// </summary>
        /// <returns>The timestamp, the level, and the message.</returns>
        public override string ToString()
            => string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{Timestamp:HH':'mm':'ss} {Level,-5} {Message}");
    }
}
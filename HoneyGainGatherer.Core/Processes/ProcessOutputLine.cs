using System;

namespace HoneyGainGatherer.Core.Processes
{
    /// <summary>
    /// Describes one line of output that a process produced.
    /// </summary>
    /// <param name="Text">The text of the line.</param>
    public sealed record ProcessOutputLine(string Text);
}
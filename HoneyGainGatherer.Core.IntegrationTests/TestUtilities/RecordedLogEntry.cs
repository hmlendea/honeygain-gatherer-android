using System.Collections.Generic;

using NuciLog.Core;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Records one line that the gatherer log accepted.
    /// </summary>
    public sealed class RecordedLogEntry
    {
        /// <summary>
        /// Initialises a new instance of the <see cref="RecordedLogEntry"/> class.
        /// </summary>
        /// <param name="operation">The operation that produced the line.</param>
        /// <param name="message">The text of the line.</param>
        /// <param name="details">The structured details of the line.</param>
        /// <param name="exception">The exception that accompanied the line, when present.</param>
        public RecordedLogEntry(
            Operation operation,
            string message,
            IReadOnlyList<LogInfo> details,
            System.Exception? exception)
        {
            Operation = operation;
            Message = message;
            Details = details;
            Exception = exception;
        }

        /// <summary>
        /// Gets the operation that produced the line.
        /// </summary>
        public Operation Operation { get; }

        /// <summary>
        /// Gets the text of the line.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the structured details of the line.
        /// </summary>
        public IReadOnlyList<LogInfo> Details { get; }

        /// <summary>
        /// Gets the exception that accompanied the line, when present.
        /// </summary>
        public System.Exception? Exception { get; }
    }
}
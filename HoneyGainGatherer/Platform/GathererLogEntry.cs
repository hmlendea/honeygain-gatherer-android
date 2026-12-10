using System;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Represents one line of the gatherer log together with the simplified form that the activity list shows.
    /// </summary>
    internal sealed class GathererLogEntry
    {
        // The logger separates its metadata with a fullwidth vertical line and the recorded
        // properties with a Greek numeral sign, and it assigns each property with a fullwidth
        // equals sign. The three characters are written as escapes so that they stay distinct.
        private const char FieldSeparator = '\uFF5C';
        private const char PropertySeparator = '\u0375';
        private const char KeyValueSeparator = '\uFF1D';

        private const int FieldCount = 4;
        private const int PropertiesFieldIndex = 3;
        private const int TimestampStartIndex = 11;
        private const int TimestampLength = 8;

        private const string MessageKey = "Message";
        private const string OperationKey = "Operation";
        private const string StatusKey = "OperationStatus";

        /// <summary>
        /// Gets the complete line exactly as it is recorded in the log file.
        /// </summary>
        internal string RawLog { get; }

        /// <summary>
        /// Gets the simplified line, which holds the short timestamp and the message.
        /// </summary>
        internal string Summary { get; }

        /// <summary>
        /// Initialises a new instance of the <see cref="GathererLogEntry"/> class.
        /// </summary>
        /// <param name="rawLog">The complete line as it is recorded in the log file.</param>
        internal GathererLogEntry(string rawLog)
        {
            ArgumentNullException.ThrowIfNull(rawLog);

            RawLog = rawLog;
            Summary = BuildSummary(rawLog);
        }

        private static string BuildSummary(string rawLog)
        {
            string[] fields = rawLog.Split([FieldSeparator], FieldCount);

            if (fields.Length < FieldCount)
            {
                return rawLog;
            }

            string timestamp = fields[0];

            if (timestamp.Length >= TimestampStartIndex + TimestampLength)
            {
                timestamp = timestamp.Substring(TimestampStartIndex, TimestampLength);
            }

            return string.Concat(timestamp, "  ", GetDescription(fields[PropertiesFieldIndex]));
        }

        private static string GetDescription(string propertiesField)
        {
            string message = string.Empty;
            string operation = string.Empty;
            string status = string.Empty;

            foreach (string property in propertiesField.Split(PropertySeparator))
            {
                int separatorIndex = property.IndexOf(KeyValueSeparator);

                if (separatorIndex < 0)
                {
                    continue;
                }

                string name = property[..separatorIndex];
                string value = property[(separatorIndex + 1)..];

                if (name.Equals(MessageKey, StringComparison.Ordinal))
                {
                    message = value;
                }
                else if (name.Equals(OperationKey, StringComparison.Ordinal))
                {
                    operation = value;
                }
                else if (name.Equals(StatusKey, StringComparison.Ordinal))
                {
                    status = value;
                }
            }

            if (!string.IsNullOrWhiteSpace(message))
            {
                return message;
            }

            return string.Concat(operation, " ", status).TrimEnd();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

using HoneyGainGatherer.Core.Logging;
using HoneyGainGatherer.Core.Storage;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Reads the most recent lines of the gatherer log file.
    /// </summary>
    public static class GathererLogReader
    {
        private const string LogFileName = "gatherer.log";

        /// <summary>
        /// Reads the most recent lines of the log file of an application directory.
        /// </summary>
        /// <param name="baseDirectory">The private application directory.</param>
        /// <param name="maximumLines">The largest number of lines to return.</param>
        /// <returns>The lines, ordered from the oldest to the newest.</returns>
        public static IReadOnlyList<GathererLogEntry> ReadRecentEntries(string baseDirectory, int maximumLines)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLines);

            GathererPaths paths = new(baseDirectory);
            string path = Path.Combine(paths.LogsDirectory, LogFileName);

            if (!File.Exists(path))
            {
                return [];
            }

            try
            {
                string[] lines = File.ReadAllLines(path);
                int startIndex = Math.Max(0, lines.Length - maximumLines);
                List<GathererLogEntry> entries = new(lines.Length - startIndex);

                for (int index = lines.Length - 1; index >= startIndex; index--)
                {
                    string line = lines[index];

                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    entries.Add(new GathererLogEntry(DateTimeOffset.Now, GathererLogLevel.Info, line));
                }

                return entries;
            }
            catch (IOException)
            {
                return [];
            }
            catch (UnauthorizedAccessException)
            {
                return [];
            }
        }

        /// <summary>
        /// Deletes the current and rotated gatherer log files.
        /// </summary>
        /// <param name="baseDirectory">The private application directory.</param>
        public static void Clear(string baseDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);

            GathererPaths paths = new(baseDirectory);

            if (!Directory.Exists(paths.LogsDirectory))
            {
                return;
            }

            foreach (string path in Directory.GetFiles(paths.LogsDirectory, string.Concat(LogFileName, "*")))
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                    // A log-clear failure must not interrupt the activity screen.
                }
                catch (UnauthorizedAccessException)
                {
                    // A log-clear failure must not interrupt the activity screen.
                }
            }
        }
    }
}
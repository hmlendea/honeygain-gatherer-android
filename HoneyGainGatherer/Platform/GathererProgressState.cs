using System;

using HoneyGainGatherer.Core.Logging;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Holds the most recent progress that the gatherer reported, so that the main screen can show it.
    /// </summary>
    public static class GathererProgressState
    {
        private static readonly object SyncRoot = new();

        private static GathererProgress current = new(string.Empty, null);

        /// <summary>
        /// Gets the most recent progress.
        /// </summary>
        public static GathererProgress Current
        {
            get
            {
                lock (SyncRoot)
                {
                    return current;
                }
            }
        }

        /// <summary>
        /// Replaces the most recent progress.
        /// </summary>
        /// <param name="progress">The progress to record.</param>
        public static void Set(GathererProgress progress)
        {
            ArgumentNullException.ThrowIfNull(progress);

            lock (SyncRoot)
            {
                current = progress;
            }
        }

        /// <summary>
        /// Clears the recorded progress.
        /// </summary>
        public static void Clear() => Set(new GathererProgress(string.Empty, null));
    }
}
using System;
using UnityEngine;

namespace Alchemia.Core
{
    /// <summary>
    /// Single source of wall-clock time for real-time systems (energy regen, later saved timers).
    /// Uses UTC unix seconds so values are save-friendly and immune to time zone changes.
    /// In the editor / development builds, time can be skipped forward to test regen.
    /// </summary>
    public static class GameClock
    {
        private static double debugOffsetSeconds;

        public static DateTime UtcNow => DateTime.UtcNow.AddSeconds(debugOffsetSeconds);

        public static double UnixSecondsNow => (UtcNow - DateTime.UnixEpoch).TotalSeconds;

        // Statics survive play sessions when domain reload is disabled; reset on each play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => debugOffsetSeconds = 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static double DebugOffsetSeconds => debugOffsetSeconds;
        public static void DebugAdvance(double seconds) => debugOffsetSeconds += seconds;
        public static void DebugReset() => debugOffsetSeconds = 0;
#endif
    }
}

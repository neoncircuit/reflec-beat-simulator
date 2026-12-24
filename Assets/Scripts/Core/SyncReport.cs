using System;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// Pure C# record of a single autoplay sync-check run. Used to verify that a
    /// chart can be judged within an acceptable timing window on the target device.
    /// </summary>
    public sealed class SyncReport
    {
        /// <summary>Largest clock drift that is within the target.</summary>
        public double DriftLimitMs { get; }

        /// <summary>Creates an empty report.</summary>
        /// <param name="audioStepMs">Length of one step of the audio clock. A smaller drift than this cannot be measured.</param>
        public SyncReport(double audioStepMs = 0.0)
        {
            DriftLimitMs = Math.Max(Constants.SyncMaxDriftMs, audioStepMs);
        }

        public double MaxTimingDeltaMs { get; private set; }
        public double MaxClockDriftMs { get; private set; }
        public int MissedNotes { get; private set; }
        public int JudgedNotes { get; private set; }

        public void RecordTimingDeltaMs(double deltaMs)
        {
            if (deltaMs > MaxTimingDeltaMs)
                MaxTimingDeltaMs = deltaMs;
        }

        public void RecordClockDriftMs(double driftMs)
        {
            if (driftMs > MaxClockDriftMs)
                MaxClockDriftMs = driftMs;
        }

        public void RecordMiss()
        {
            MissedNotes++;
        }

        public void RecordJudged()
        {
            JudgedNotes++;
        }

        /// <summary>
        /// Returns true if the run is within the target tolerances: no misses,
        /// each hit handled within about one frame, and a small clock drift.
        /// </summary>
        public bool IsWithinTarget()
        {
            return MissedNotes == 0 &&
                   MaxTimingDeltaMs < Constants.SyncMaxLateMs &&
                   MaxClockDriftMs < DriftLimitMs;
        }
    }
}

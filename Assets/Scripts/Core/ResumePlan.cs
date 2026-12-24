using System;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// Times for a song that continues after a pause. All DSP times come from one reading of the
    /// audio clock, so the music and the notes continue from the same point.
    /// </summary>
    public readonly struct ResumePlan
    {
        /// <summary>DSP time when the count-in ends and the notes move again.</summary>
        public double ContinueDspTime { get; }

        /// <summary>DSP time when the song would have started, if there had been no pause.</summary>
        public double SongStartDspTime { get; }

        /// <summary>DSP time to schedule the music at. It is later than the count-in if the music had not started yet.</summary>
        public double AudioDspTime { get; }

        /// <summary>Position in the clip to play from, in seconds.</summary>
        public double ClipPositionSec { get; }

        /// <summary>False if the music had already ended at the pause.</summary>
        public bool HasAudio { get; }

        /// <summary>Makes a plan to continue after a count-in.</summary>
        /// <param name="nowDspTime">Current DSP time.</param>
        /// <param name="countInSec">Length of the count-in.</param>
        /// <param name="playedSec">DSP time from the song start to the pause. Negative before the music starts.</param>
        /// <param name="clipStartSec">Position in the clip where the song starts. It is not 0 in a preview.</param>
        /// <param name="clipLengthSec">Length of the clip.</param>
        public ResumePlan(double nowDspTime, double countInSec, double playedSec, double clipStartSec, double clipLengthSec)
        {
            ContinueDspTime = nowDspTime + countInSec;
            SongStartDspTime = ContinueDspTime - playedSec;
            AudioDspTime = Math.Max(ContinueDspTime, SongStartDspTime);
            ClipPositionSec = clipStartSec + Math.Max(0.0, playedSec);
            HasAudio = ClipPositionSec < clipLengthSec;
        }
    }
}

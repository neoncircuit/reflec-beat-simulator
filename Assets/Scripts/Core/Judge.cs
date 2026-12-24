using System;
using System.Collections.Generic;

namespace ReflecBeatSimulator.Core
{
    /// <summary>Judgment logic: time windows and note matching.</summary>
    public static class Judge
    {
        /// <summary>Returns the grade for an absolute time delta, ignoring sign.</summary>
        public static Judgment Grade(double absDeltaSec)
        {
            if (absDeltaSec <= Constants.JustWindow)
                return Judgment.Just;
            if (absDeltaSec <= Constants.GreatWindow)
                return Judgment.Great;
            if (absDeltaSec <= Constants.GoodWindow)
                return Judgment.Good;
            return Judgment.Miss;
        }

        /// <summary>
        /// Finds the best unjudged note for a touch. Returns null if no candidate is within
        /// the time and spatial windows.
        /// </summary>
        /// <param name="touchTime">Song time of the touch, in seconds.</param>
        /// <param name="touchX">Normalized X of the touch on the playfield.</param>
        /// <param name="candidates">Notes that are not judged yet.</param>
        /// <param name="layer">Part of the playfield that the touch is on.</param>
        public static (Note note, Judgment grade)? JudgeTouch(
            double touchTime,
            double touchX,
            IEnumerable<Note> candidates,
            TouchLayer layer = TouchLayer.Any)
        {
            Note best = null;
            double bestAbs = double.MaxValue;

            foreach (var note in candidates)
            {
                if (note == null)
                    continue;

                if (!CanMatchType(note.Type))
                    continue;

                if (!IsOnLayer(note, layer))
                    continue;

                double dt = Math.Abs(touchTime - note.TimeSec);
                if (dt > Constants.GoodWindow)
                    continue;

                if (!IsInSpatialWindow(note, touchX))
                    continue;

                if (dt < bestAbs)
                {
                    best = note;
                    bestAbs = dt;
                }
            }

            if (best == null)
                return null;

            return (best, Grade(bestAbs));
        }

        /// <summary>True when a touch at this time is too late to hit a note, or to release it, at the target time.</summary>
        /// <param name="touchTime">Song time that a touch would get now, with the calibrated input offset removed.</param>
        /// <param name="targetTime">Song time of the note head or of its release.</param>
        public static bool IsTooLate(double touchTime, double targetTime)
        {
            return touchTime > targetTime + Constants.GoodWindow;
        }

        /// <summary>True if a touch at this position can hold the long note.</summary>
        public static bool CanHold(Note note, double touchX, TouchLayer layer)
        {
            return note.Type == NoteType.Long && IsOnLayer(note, layer) && IsInSpatialWindow(note, touchX);
        }

        /// <summary>
        /// True if there is a place where one touch can hit either note. A note in a circle and a note on the line do not
        /// share a touch, because the game knows which part of the playfield the touch is on.
        /// </summary>
        public static bool CanOneTouchHitBoth(Note a, Note b)
        {
            if (a.Type == NoteType.BigBang || b.Type == NoteType.BigBang)
                return true;

            bool isTop = a.Type == NoteType.Top;
            if (isTop != (b.Type == NoteType.Top))
                return false;

            // The two regions touch at exactly two half-widths. A float cannot show that limit exactly.
            return isTop ? a.Zone == b.Zone : Math.Abs(a.X - b.X) < 2.0 * Constants.TapHitHalfWidth - 1e-6;
        }

        private static bool CanMatchType(string type)
        {
            return type == NoteType.Tap ||
                   type == NoteType.Long ||
                   type == NoteType.Vertical ||
                   type == NoteType.Top ||
                   type == NoteType.BigBang;
        }

        /// <summary>Returns the worse of two grades, where MISS is worst and JUST is best.</summary>
        public static Judgment Worse(Judgment a, Judgment b)
        {
            return Rank(a) > Rank(b) ? a : b;
        }

        private static int Rank(Judgment grade)
        {
            switch (grade)
            {
                case Judgment.Just: return 0;
                case Judgment.Great: return 1;
                case Judgment.Good: return 2;
                case Judgment.Miss: return 3;
                default: return 3;
            }
        }

        /// <summary>Grades a long-note release. The caller combines this with the head grade via <see cref="Worse"/>.</summary>
        public static Judgment JudgeRelease(double releaseTime, Note note)
        {
            if (note.Type != NoteType.Long)
                throw new ArgumentException("Release grading only applies to long notes.", nameof(note));

            return Grade(Math.Abs(releaseTime - note.EndTimeSec));
        }

        private static bool IsOnLayer(Note note, TouchLayer layer)
        {
            if (layer == TouchLayer.Any || note.Type == NoteType.BigBang)
                return true;

            return (note.Type == NoteType.Top) == (layer == TouchLayer.Circles);
        }

        private static bool IsInSpatialWindow(Note note, double touchX)
        {
            if (note.Type == NoteType.BigBang)
                return true;

            if (note.Type == NoteType.Top)
                return NoteZoneAtX(touchX) == note.Zone;

            return Math.Abs(touchX - note.X) <= Constants.TapHitHalfWidth;
        }

        private static int NoteZoneAtX(double x)
        {
            if (x < 1.0 / 3.0)
                return 0;
            if (x < 2.0 / 3.0)
                return 1;
            return 2;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// Selects the path of each note, so that a song looks like a game of air hockey. A note comes from the place
    /// where the rival hit the last one, and a rival note leaves from the place where the player hit the last one.
    /// The paths come from the chart only, so a chart always looks the same.
    /// </summary>
    public static class NotePathPlanner
    {
        /// <summary>A tap can bounce only if the notes before and after it are this far away, in seconds.</summary>
        public const double MinBounceGapSec = 0.3;

        /// <summary>One of this many taps that can bounce does bounce.</summary>
        public const int BounceEvery = 3;

        /// <summary>The last wall is before this part of the path, so that there is time to see where the note goes.</summary>
        public const float LatestWall = 0.66f;

        /// <summary>Smallest distance between the starts of two notes that arrive together.</summary>
        public const float MinChordGap = 0.12f;

        /// <summary>A long note with a smaller sideways motion than this is not steep.</summary>
        public const float MinSteepLong = 0.42f;

        private const float MaxSteepLong = 0.6f;
        // The circles are at about this part of the way to the line.
        private const float CircleProgress = 0.79f;
        // Half of a circle and half of the bar, with some space.
        private const float CircleClearance = 0.1f;
        private const double CircleClearSec = 0.3;
        private const float MinTapSlant = 0.15f;
        private const float MaxTapSlant = 0.55f;
        private const float EdgeX = 0.06f;
        private const float MaxBounceLength = 1.25f;
        private const double SameMomentSec = 0.002;
        private const double RallyBeforeSec = 0.6;
        private const double RallyAfterSec = 0.1;
        private const int TicksPerPlace = 1920;
        private static readonly float[] ChordShifts = { 0.15f, -0.15f, 0.25f, -0.25f, 0.35f, -0.35f, 0.1f, -0.1f };

        /// <summary>Returns the path of each note.</summary>
        /// <param name="notes">All notes of the chart, with their times calculated.</param>
        /// <param name="approachTimeSec">Time from the start of a path to the target, in seconds.</param>
        public static Dictionary<Note, NotePath> Plan(IEnumerable<Note> notes, double approachTimeSec)
        {
            if (notes == null)
                throw new ArgumentNullException(nameof(notes));

            Note[] sorted = notes.OrderBy(n => n.TimeSec).ToArray();
            Note[] rival = sorted.Where(n => n.IsRival).ToArray();
            List<Note[]> moments = Moments(sorted.Where(n => !n.IsRival));
            var paths = new Dictionary<Note, NotePath>(sorted.Length);

            Note[] circles = sorted.Where(n => !n.IsRival && n.Type == NoteType.Top).ToArray();
            Dictionary<Note, Note> links = NoteLinks.Find(sorted);
            bool nextIsSteep = true;
            int canBounce = 0;
            for (int i = 0; i < moments.Count; i++)
            {
                Note[] moment = moments[i];
                double time = moment[0].TimeSec;
                float place = LastX(rival, time - approachTimeSec) ?? PlaceOf(moment[0]);
                if (moment.Length > 1)
                {
                    PlanChord(moment, place, paths);
                    continue;
                }

                Note note = moment[0];
                // The first note of a linked group already selected the path of this one.
                if (paths.ContainsKey(note))
                    continue;

                if (links.ContainsKey(note))
                {
                    PlanLinked(note, links, place, paths);
                    continue;
                }

                if (note.Type == NoteType.Long)
                {
                    // One of two long notes is steep. If a circle note is in the way, the next one is steep instead.
                    NotePath steep = Slant(note.X, place, MinSteepLong, MaxSteepLong);
                    bool isSteep = nextIsSteep && !circles.Any(c => BarCoversCircle(note, steep, c, approachTimeSec));
                    paths[note] = isSteep ? steep : SinglePath(note, place);
                    nextIsSteep = !isSteep;
                    continue;
                }

                bool alone = (i == 0 || time - moments[i - 1][0].TimeSec >= MinBounceGapSec)
                    && (i == moments.Count - 1 || moments[i + 1][0].TimeSec - time >= MinBounceGapSec);
                bool bounces = IsPlainTap(note) && alone && canBounce++ % BounceEvery == 0;
                paths[note] = bounces ? OneWall(note.X, place) : SinglePath(note, place);
            }

            Note[] player = sorted.Where(n => !n.IsRival && n.Type != NoteType.BigBang).ToArray();
            foreach (Note note in rival)
                paths[note] = RivalPath(note, LastX(player, note.TimeSec - approachTimeSec));

            return paths;
        }

        /// <summary>Returns a straight path for each note, for a player who wants to learn a song without angles.</summary>
        /// <param name="notes">All notes of the chart.</param>
        public static Dictionary<Note, NotePath> PlanStraight(IEnumerable<Note> notes)
        {
            if (notes == null)
                throw new ArgumentNullException(nameof(notes));

            return notes.ToDictionary(n => n, n => NotePath.Straight(TargetX(n)));
        }

        /// <summary>Returns the path of a Just Reflect shot. It hits the far wall, and then the rival's line near the center.</summary>
        /// <param name="startX">Normalized X on the player's line.</param>
        public static NotePath ReflectPath(float startX)
        {
            bool right = startX < 0.5f;
            return new NotePath(startX, right ? 0.35f : 0.65f, 1, right);
        }

        /// <summary>Returns the normalized X of the target of a note.</summary>
        public static float TargetX(Note note)
        {
            if (note.Type == NoteType.BigBang)
                return 0.5f;

            return note.Type == NoteType.Top ? (note.Zone + 0.5f) / 3f : note.X;
        }

        private static NotePath SinglePath(Note note, float place)
        {
            float x = TargetX(note);
            switch (note.Type)
            {
                case NoteType.Tap:
                    return note.IsGold ? TwoWalls(x, place) : Slant(x, place, MinTapSlant, MaxTapSlant);
                case NoteType.Long:
                    // The bar stays on the screen during the hold, so most bars must not cover much of the playfield.
                    return Slant(x, place, 0.08f, 0.2f);
                case NoteType.Top:
                    return Slant(x, place, 0.1f, 0.3f);
                default:
                    return NotePath.Straight(x);
            }
        }

        /// <summary>Returns true if the bar of a long note is across a circle near the time that the circle note arrives.</summary>
        private static bool BarCoversCircle(Note longNote, NotePath path, Note circle, double approachTimeSec)
        {
            double early = (1f - CircleProgress) * approachTimeSec;
            return circle.TimeSec >= longNote.TimeSec - early - CircleClearSec
                && circle.TimeSec <= longNote.EndTimeSec - early + CircleClearSec
                && Math.Abs(path.At(CircleProgress) - TargetX(circle)) < CircleClearance;
        }

        private static NotePath RivalPath(Note note, float? hitX)
        {
            float x = TargetX(note);
            if (note.Type != NoteType.Tap && note.Type != NoteType.Long && note.Type != NoteType.Top)
                return NotePath.Straight(x);

            return hitX.HasValue ? new NotePath(hitX.Value, x) : Slant(x, PlaceOf(note), MinTapSlant, MaxTapSlant);
        }

        /// <summary>Moves the starts of notes that arrive together by the same distance, so their paths do not cross.</summary>
        private static void PlanChord(Note[] moment, float place, Dictionary<Note, NotePath> paths)
        {
            foreach (Note note in moment)
                paths[note] = MovesInChord(note) ? NotePath.Straight(TargetX(note)) : SinglePath(note, place);

            Note[] moving = moment.Where(MovesInChord).ToArray();
            if (moving.Length == 0)
                return;

            float[] still = moment.Where(n => n.Type == NoteType.Vertical).Select(TargetX).ToArray();
            float wanted = place - moving.Average(TargetX);
            foreach (float shift in ChordShifts.OrderBy(s => Math.Abs(s - wanted)))
            {
                if (!moving.All(n => ShiftFits(TargetX(n), shift, still)))
                    continue;

                foreach (Note note in moving)
                    paths[note] = new NotePath(TargetX(note) + shift, TargetX(note));
                return;
            }
        }

        /// <summary>Moves the starts of linked notes by the same distance, so that the line between them keeps its angle.</summary>
        private static void PlanLinked(Note first, Dictionary<Note, Note> links, float place, Dictionary<Note, NotePath> paths)
        {
            var group = new List<Note> { first };
            while (links.TryGetValue(group[group.Count - 1], out Note next))
                group.Add(next);

            // The free space on each side of the group.
            float left = Math.Max(0f, group.Min(TargetX) - EdgeX);
            float right = Math.Max(0f, 1f - EdgeX - group.Max(TargetX));
            float wanted = place - TargetX(first);
            bool toRight = wanted > 0f ? right >= MinTapSlant || right >= left : left < MinTapSlant && right > left;
            float shift = Math.Min(toRight ? right : left, Clamp(Math.Abs(wanted), MinTapSlant, MaxTapSlant));
            foreach (Note note in group)
                paths[note] = new NotePath(TargetX(note) + (toRight ? shift : -shift), TargetX(note));
        }

        private static bool ShiftFits(float x, float shift, float[] still)
        {
            float start = x + shift;
            return start >= EdgeX && start <= 1f - EdgeX
                && still.All(s => Math.Sign(start - s) == Math.Sign(x - s) && Math.Abs(start - s) >= MinChordGap);
        }

        private static bool MovesInChord(Note note) =>
            IsPlainTap(note) || note.Type == NoteType.Long || note.Type == NoteType.Top;

        private static bool IsPlainTap(Note note) => note.Type == NoteType.Tap && !note.IsGold;

        /// <summary>A straight line from near the place to the target, with a limit on the angle.</summary>
        private static NotePath Slant(float x, float place, float min, float max)
        {
            float shift = place - x;
            float side = shift != 0f ? Math.Sign(shift) : x < 0.5f ? 1f : -1f;
            float start = Clamp(x + side * Clamp(Math.Abs(shift), min, max), EdgeX, 1f - EdgeX);
            // Near the side there is no space, so the note comes from the other direction.
            if (Math.Abs(start - x) < min)
                start = x + (x < 0.5f ? min : -min);

            return new NotePath(start, x);
        }

        /// <summary>A path that hits one wall. It uses the wall that lets the note start nearest to the place.</summary>
        private static NotePath OneWall(float x, float place)
        {
            NotePath left = OneWall(x, place, right: false);
            NotePath right = OneWall(x, place, right: true);
            bool leftIsFlat = left.Length < 0.45f;
            bool rightIsFlat = right.Length < 0.45f;
            if (leftIsFlat != rightIsFlat)
                return leftIsFlat ? right : left;

            return Math.Abs(left.StartX - place) <= Math.Abs(right.StartX - place) ? left : right;
        }

        private static NotePath OneWall(float x, float place, bool right)
        {
            float wall = right ? 1f - NotePath.WallMargin : NotePath.WallMargin;
            float after = Math.Abs(x - wall);
            float longest = Math.Min(after * LatestWall / (1f - LatestWall), Math.Max(MaxBounceLength - after, after / 3f));
            float before = Clamp(Math.Abs(place - wall), after / 3f, longest);
            return new NotePath(right ? wall - before : wall + before, x, 1, right);
        }

        /// <summary>A path that hits both walls. The last wall is the far one, so the note has a long way to the target.</summary>
        private static NotePath TwoWalls(float x, float place)
        {
            bool rightFirst = x >= 0.5f;
            float start = rightFirst ? Clamp(place, 0.7f, 0.9f) : Clamp(place, 0.1f, 0.3f);
            return new NotePath(start, x, 2, rightFirst);
        }

        /// <summary>Returns where the last note before a time was hit, or null if there was no note a short time before.</summary>
        private static float? LastX(Note[] sorted, double time)
        {
            for (int i = sorted.Length - 1; i >= 0; i--)
            {
                if (sorted[i].TimeSec <= time + RallyAfterSec)
                    return sorted[i].TimeSec >= time - RallyBeforeSec ? TargetX(sorted[i]) : (float?)null;
            }

            return null;
        }

        /// <summary>Returns the place that notes come from when there is no rally. It changes with each 4 beats.</summary>
        private static float PlaceOf(Note note)
        {
            // Steps of the golden ratio: each place is far from the one before it.
            double step = note.Tick / TicksPerPlace * 0.618034 + 0.5;
            return 0.12f + 0.76f * (float)(step - Math.Floor(step));
        }

        /// <summary>Puts notes that arrive together in one group.</summary>
        /// <param name="sorted">Notes in the order of their times.</param>
        internal static List<Note[]> Moments(IEnumerable<Note> sorted)
        {
            var moments = new List<Note[]>();
            var current = new List<Note>();
            foreach (Note note in sorted)
            {
                if (current.Count > 0 && note.TimeSec - current[0].TimeSec > SameMomentSec)
                {
                    moments.Add(current.ToArray());
                    current.Clear();
                }

                current.Add(note);
            }

            if (current.Count > 0)
                moments.Add(current.ToArray());
            return moments;
        }

        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
}

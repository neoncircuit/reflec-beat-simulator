using System;
using System.Collections.Generic;
using System.Linq;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// Finds taps that the player can read as one group: taps on the same spot, and quick taps that go to the next spot.
    /// The game draws a line between them. This is visual only: the player taps each note.
    /// </summary>
    public static class NoteLinks
    {
        /// <summary>Longest time between two linked taps on the same spot, in seconds.</summary>
        public const double SameSpotSec = 0.5;

        /// <summary>Longest time between two linked taps on different spots, in seconds.</summary>
        public const double QuickRunSec = 0.36;

        /// <summary>Largest distance between two linked taps, in widths of the playfield.</summary>
        public const float RunStep = 0.13f;

        private const float SameSpot = 0.001f;

        /// <summary>Returns the next note for each note that has a link.</summary>
        /// <param name="notes">Notes of the chart, with their times calculated.</param>
        public static Dictionary<Note, Note> Find(IEnumerable<Note> notes)
        {
            if (notes == null)
                throw new ArgumentNullException(nameof(notes));

            var links = new Dictionary<Note, Note>();
            List<Note[]> moments = NotePathPlanner.Moments(notes.Where(n => !n.IsRival).OrderBy(n => n.TimeSec));
            for (int i = 0; i + 1 < moments.Count; i++)
            {
                if (moments[i].Length == 1 && moments[i + 1].Length == 1 && AreLinked(moments[i][0], moments[i + 1][0]))
                    links[moments[i][0]] = moments[i + 1][0];
            }

            return links;
        }

        private static bool AreLinked(Note note, Note next)
        {
            if (!CanLink(note) || !CanLink(next))
                return false;

            double gap = next.TimeSec - note.TimeSec;
            float distance = Math.Abs(next.X - note.X);
            return distance <= SameSpot ? gap <= SameSpotSec : distance <= RunStep && gap <= QuickRunSec;
        }

        private static bool CanLink(Note note) => note.Type == NoteType.Tap && !note.IsGold;
    }
}

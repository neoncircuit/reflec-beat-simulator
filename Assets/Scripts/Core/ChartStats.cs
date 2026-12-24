using System;
using System.Collections.Generic;
using System.Linq;

namespace ReflecBeatSimulator.Core
{
    /// <summary>How busy a chart is. Only the player notes count, unless the name says something different.</summary>
    public sealed class ChartStats
    {
        /// <summary>Length of the section for <see cref="BusiestNotesPerSec"/>, in seconds.</summary>
        public const double BusiestSectionSec = 4.0;

        /// <summary>Number of notes for the player.</summary>
        public int PlayerNotes { get; }

        /// <summary>Number of notes for the rival.</summary>
        public int RivalNotes { get; }

        /// <summary>Notes in each second, from the first note to the last note. Zero if there are less than two notes.</summary>
        public double NotesPerSec { get; }

        /// <summary>Notes in each second, in the busiest section of the chart.</summary>
        public double BusiestNotesPerSec { get; }

        /// <summary>Calculates the numbers for a chart from <see cref="ChartParser"/>.</summary>
        public ChartStats(Chart chart)
        {
            if (chart == null)
                throw new ArgumentNullException(nameof(chart));

            List<double> times = chart.Notes.Where(n => !n.IsRival).Select(n => n.TimeSec).OrderBy(t => t).ToList();
            PlayerNotes = times.Count;
            RivalNotes = chart.Notes.Count - times.Count;

            double length = times.Count > 0 ? times[times.Count - 1] - times[0] : 0.0;
            NotesPerSec = length > 0.0 ? times.Count / length : 0.0;

            int first = 0;
            int most = 0;
            for (int last = 0; last < times.Count; last++)
            {
                while (times[last] - times[first] >= BusiestSectionSec)
                    first++;

                most = Math.Max(most, last - first + 1);
            }

            BusiestNotesPerSec = most / BusiestSectionSec;
        }
    }
}

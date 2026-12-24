#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ReflecBeatSimulator.Core;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>One chart folder as the Chart Preview window shows it: the chart and its check, or the reason that it does not load.</summary>
    public sealed class ChartReport
    {
        /// <summary>Full path of the chart folder.</summary>
        public string Directory { get; }

        /// <summary>The chart, or <c>null</c> if it cannot be read.</summary>
        public Chart Chart { get; private set; }

        /// <summary>Why the chart cannot be read; <c>null</c> if it can.</summary>
        public string Error { get; private set; }

        /// <summary>How busy the chart is; <c>null</c> if the chart cannot be read.</summary>
        public ChartStats Stats { get; private set; }

        /// <summary>Places that a player possibly cannot play. Empty if the chart cannot be read.</summary>
        public IReadOnlyList<ChartProblem> Problems { get; private set; } = Array.Empty<ChartProblem>();

        /// <summary>Name for the list: the title and level, or the folder name if the chart cannot be read.</summary>
        public string Label => Chart != null
            ? $"{Chart.Meta.Title} - {Chart.Meta.Artist} [{Chart.Meta.Difficulty} {Chart.Meta.Level}]"
            : $"{Path.GetFileName(Directory)} (cannot be read)";

        private ChartReport(string directory)
        {
            Directory = directory;
        }

        /// <summary>Reads and checks the chart in a folder. Never throws for a chart with errors.</summary>
        /// <param name="directory">Full path of the chart folder.</param>
        public static ChartReport Read(string directory)
        {
            var report = new ChartReport(directory);
            try
            {
                string path = System.IO.Directory.GetFiles(directory, "*.rbchart.json").FirstOrDefault();
                if (path == null)
                {
                    report.Error = "There is no *.rbchart.json file in this folder.";
                    return report;
                }

                Chart chart = ChartParser.Parse(File.ReadAllText(path));
                report.Stats = new ChartStats(chart);
                report.Problems = ChartCheck.FindProblems(chart);
                report.Chart = chart;
            }
            catch (Exception ex)
            {
                report.Error = ex.Message;
            }

            return report;
        }
    }
}
#endif

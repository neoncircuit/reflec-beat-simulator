using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Loads a chart folder: parses the JSON file and loads its companion audio.</summary>
    public static class ChartLoader
    {
        /// <summary>Loads the first <see cref="*.rbchart.json"/> in <paramref name="chartDirectory"/> and its audio.</summary>
        public static async Task<(Chart chart, AudioClip audio)> LoadAsync(string chartDirectory, CancellationToken cancellationToken = default)
        {
            string chartPath = FindChartFile(chartDirectory);
            string json = await File.ReadAllTextAsync(chartPath, cancellationToken);
            Chart chart = ChartParser.Parse(json);

            string audioPath = ResolveAudioPath(chartDirectory, chart.Meta.AudioFile);
            AudioClip audio = await AudioLoader.LoadAsync(audioPath, cancellationToken);

            return (chart, audio);
        }

        /// <summary>
        /// Returns the full path of the music of a chart. The music can be in a folder next to the chart folder, so that
        /// several charts can share it. It cannot be outside the folder that contains the chart folders.
        /// </summary>
        /// <param name="chartDirectory">Full path of the chart folder.</param>
        /// <param name="audioFile">The <c>meta.audioFile</c> value: a path from the chart folder.</param>
        public static string ResolveAudioPath(string chartDirectory, string audioFile)
        {
            string audioPath = Path.GetFullPath(Path.Combine(chartDirectory, audioFile));
            string root = Path.GetFullPath(Path.Combine(chartDirectory, ".."));

            if (!audioPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidOperationException($"The audio file must be in the chart folder, or in a folder next to it: '{audioFile}'");

            return audioPath;
        }

        private static string FindChartFile(string directory)
        {
            foreach (string file in Directory.GetFiles(directory, "*.rbchart.json"))
                return file;

            throw new FileNotFoundException($"No *.rbchart.json found in '{directory}'");
        }
    }
}

using System.Collections.Generic;
using ReflecBeatSimulator.Core;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>One chart in a <see cref="SongPack"/>.</summary>
    public sealed class SongPackSong
    {
        /// <summary>Name of the chart folder.</summary>
        public string Folder { get; }

        /// <summary>Title, artist, level, and the other data of the chart.</summary>
        public ChartMeta Meta { get; }

        /// <summary>The places that a player possibly cannot play. The player can install the chart with them.</summary>
        public IReadOnlyList<ChartProblem> Problems { get; }

        /// <summary>Path of the chart in the charts folder, with "/".</summary>
        internal string ChartPath { get; }

        /// <summary>Path of the music in the charts folder, with "/".</summary>
        internal string MusicPath { get; }

        internal SongPackSong(string folder, Chart chart, string chartPath, string musicPath)
        {
            Folder = folder;
            Meta = chart.Meta;
            Problems = ChartCheck.FindProblems(chart);
            ChartPath = chartPath;
            MusicPath = musicPath;
        }
    }
}

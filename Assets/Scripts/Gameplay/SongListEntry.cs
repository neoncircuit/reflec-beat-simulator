using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>One song in the song list: the chart folder, and the text that the list shows.</summary>
    public sealed class SongListEntry
    {
        /// <summary>Full path of the chart folder.</summary>
        public string Directory { get; private set; }

        /// <summary>Title of the song, or the folder name if the chart cannot be read.</summary>
        public string Title { get; private set; }

        /// <summary>Artist of the song. Empty if the chart cannot be read.</summary>
        public string Artist { get; private set; }

        /// <summary>Level of the chart, or null if the chart cannot be read.</summary>
        public int? Level { get; private set; }

        /// <summary>True if the player added this song. False for a song of the game.</summary>
        public bool IsAdded => InstalledSongs.IsAdded(Directory);

        /// <summary>
        /// Reads the charts in these folders. The easiest chart is first. Charts with the same level are in the order
        /// of their titles. Charts that cannot be read are last.
        /// </summary>
        /// <param name="directories">Full paths of the chart folders.</param>
        public static List<SongListEntry> ReadSorted(IEnumerable<string> directories)
        {
            return directories.Select(Read)
                .OrderBy(entry => entry.Level ?? int.MaxValue)
                .ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Directory, StringComparer.Ordinal)
                .ToList();
        }

        private static SongListEntry Read(string directory)
        {
            try
            {
                string chartPath = System.IO.Directory.GetFiles(directory, "*.rbchart.json").First();
                ChartMeta meta = ChartParser.Parse(File.ReadAllText(chartPath)).Meta;
                return new SongListEntry { Directory = directory, Title = meta.Title, Artist = meta.Artist, Level = meta.Level };
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SongListEntry: cannot read the chart in '{directory}': {ex.Message}");
                return new SongListEntry { Directory = directory, Title = Path.GetFileName(directory), Artist = string.Empty };
            }
        }
    }
}

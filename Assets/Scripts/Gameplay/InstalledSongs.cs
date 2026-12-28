using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Tells which songs the player added, and removes them from the charts folder.</summary>
    public static class InstalledSongs
    {
        /// <summary>True if the player added this song. False for a song of the game.</summary>
        /// <param name="directory">Full path of the chart folder.</param>
        public static bool IsAdded(string directory) => !ContentBootstrapper.IsBundledFolder(Path.GetFileName(directory));

        /// <summary>
        /// Deletes the chart of a song that the player added. It also deletes the music if no other chart uses it.
        /// It keeps files of other types, and it keeps the songs of the game.
        /// </summary>
        /// <param name="chartsRoot">The folder of the installed charts.</param>
        /// <param name="directory">Full path of the chart folder. It must be in the charts folder.</param>
        /// <exception cref="SongPackException">The song cannot be removed.</exception>
        public static void Remove(string chartsRoot, string directory)
        {
            if (!IsSongFolder(chartsRoot, directory))
                throw new SongPackException("This song is part of the game, so it stays.");

            string[] music;
            try
            {
                string[] charts = ChartsIn(directory);
                music = MusicOf(charts);

                // The charts are first, so that a song in the list always has its music.
                foreach (string chart in charts)
                    File.Delete(chart);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                throw new SongPackException("The song cannot be removed. Close the game and try again.", ex);
            }

            try
            {
                DeleteUnusedMusic(chartsRoot, music);
                DeleteIfEmpty(directory);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                // The song is not in the list now, so this is not a problem for the player.
                Debug.LogWarning($"InstalledSongs: cannot delete all the files of '{directory}': {ex.Message}");
            }
        }

        private static void DeleteUnusedMusic(string chartsRoot, string[] music)
        {
            string[] used = MusicOf(Directory.GetDirectories(chartsRoot).SelectMany(ChartsIn));
            foreach (string path in music)
            {
                // A chart can have any path in it, so this deletes only a file in a folder of the player.
                string folder = Path.GetDirectoryName(path);
                if (!IsSongFolder(chartsRoot, folder) || used.Any(other => SongPack.IsSamePath(other, path)))
                    continue;

                if (File.Exists(path))
                    File.Delete(path);
                DeleteIfEmpty(folder);
            }
        }

        private static string[] MusicOf(IEnumerable<string> charts) => charts.Select(SongPack.InstalledMusicPath).Where(path => path != null).ToArray();

        /// <summary>True for a folder directly in the charts folder that does not have the name of a song of the game.</summary>
        private static bool IsSongFolder(string chartsRoot, string directory)
        {
            string parent = Path.GetDirectoryName(Path.GetFullPath(directory));
            return parent != null && SongPack.IsSamePath(parent, chartsRoot) && IsAdded(directory);
        }

        private static string[] ChartsIn(string directory) => Directory.GetFiles(directory, "*.rbchart.json");

        private static void DeleteIfEmpty(string directory)
        {
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
    }
}

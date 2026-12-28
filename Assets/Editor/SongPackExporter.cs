#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>Makes a zip file with all the levels of a song and its music, for a <see cref="SongPack"/>.</summary>
    public static class SongPackExporter
    {
        /// <summary>Exports a chart and the other charts next to it that have the same music.</summary>
        /// <param name="chartDirectory">Full path of the folder of one of the charts.</param>
        /// <param name="zipPath">Full path of the zip file to make or replace.</param>
        /// <param name="error">Reason for a failure, for the user; <c>null</c> on success.</param>
        /// <returns>The titles of the exported charts, or <c>null</c> if the export failed.</returns>
        public static List<string> Export(string chartDirectory, string zipPath, out string error)
        {
            error = null;
            string temp = zipPath + ".export";
            try
            {
                WriteZip(FindLevels(chartDirectory), temp);

                // The game does the same check, so a bad file never leaves this computer.
                List<string> titles;
                using (SongPack pack = SongPack.Open(temp))
                    titles = pack.Songs.Select(song => song.Meta.Title).ToList();

                SafeFile.Replace(zipPath, next => File.Copy(temp, next, overwrite: true));
                return titles;
            }
            catch (Exception ex) when (ex is SongPackException || ex is RbChartException || ex is InvalidOperationException || SafeFile.IsFileError(ex))
            {
                error = ex.Message;
                return null;
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }

        /// <summary>Returns the folder of the chart, and the folders next to it whose charts have the same music.</summary>
        private static List<string> FindLevels(string chartDirectory)
        {
            string music = MusicOf(chartDirectory);
            var levels = new List<string> { chartDirectory };
            foreach (string directory in Directory.GetDirectories(Path.GetDirectoryName(Path.GetFullPath(chartDirectory))).OrderBy(d => d, StringComparer.Ordinal))
            {
                // A new chart can have a copy of the music of a bundled song. That song is in each game already.
                bool isOther = directory != Path.GetFullPath(chartDirectory) && !ContentBootstrapper.IsBundledFolder(Path.GetFileName(directory));
                if (isOther && HasMusic(directory, music))
                    levels.Add(directory);
            }

            return levels;
        }

        private static bool HasMusic(string directory, string music)
        {
            try
            {
                return Directory.GetFiles(directory, "*.rbchart.json").Length > 0 && HaveSameContent(MusicOf(directory), music);
            }
            catch (Exception ex) when (ex is RbChartException || ex is InvalidOperationException || SafeFile.IsFileError(ex))
            {
                // A different chart that has an error must not stop this export.
                return false;
            }
        }

        private static string MusicOf(string directory)
        {
            string chart = Directory.GetFiles(directory, "*.rbchart.json").First();
            return ChartLoader.ResolveAudioPath(Path.GetFullPath(directory), ChartParser.Parse(File.ReadAllText(chart)).Meta.AudioFile);
        }

        private static bool HaveSameContent(string a, string b)
        {
            return a == b || (new FileInfo(a).Length == new FileInfo(b).Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)));
        }

        private static void WriteZip(List<string> chartDirectories, string zipPath)
        {
            string root = Path.GetDirectoryName(Path.GetFullPath(chartDirectories[0]));
            IEnumerable<string> files = chartDirectories
                .SelectMany(directory => Directory.GetFiles(Path.GetFullPath(directory), "*.rbchart.json").Append(MusicOf(directory)))
                .Distinct();

            using FileStream stream = File.Create(zipPath);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
            foreach (string file in files)
            {
                string name = file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                using Stream entry = archive.CreateEntry(name).Open();
                using FileStream source = File.OpenRead(file);
                source.CopyTo(entry);
            }
        }
    }
}
#endif

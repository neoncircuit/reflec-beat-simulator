using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// A zip file with songs from another person. <see cref="Open"/> checks all of it, and <see cref="Install"/> adds
    /// the songs to the charts folder. Do not trust the content: only the charts and their music are written, and
    /// only to the charts folder.
    /// </summary>
    public sealed class SongPack : IDisposable
    {
        /// <summary>The largest zip file, and the largest size of the songs in it.</summary>
        public const long MaxTotalBytes = 300L * 1024 * 1024;

        /// <summary>The largest chart file.</summary>
        public const long MaxChartBytes = 2L * 1024 * 1024;

        /// <summary>The largest number of notes in one chart.</summary>
        public const int MaxNotes = 3000;

        /// <summary>The largest number of files in the zip file.</summary>
        public const int MaxFiles = 1000;

        private const int MaxNameBytes = 200;
        private const string ChartSuffix = ".rbchart.json";
        private const string InvalidNameChars = "<>:\"|?*\\/";

        private readonly ZipArchive _archive;
        private readonly Dictionary<string, ZipArchiveEntry> _files = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly List<SongPackSong> _songs = new List<SongPackSong>();

        /// <summary>The songs in the file. The easiest song is first.</summary>
        public IReadOnlyList<SongPackSong> Songs => _songs;

        /// <summary>Size of the charts and their music on the device, in bytes.</summary>
        public long TotalBytes { get; private set; }

        private SongPack(ZipArchive archive)
        {
            _archive = archive;
        }

        /// <summary>Opens and checks a song file. It writes nothing. Dispose the result to close the file.</summary>
        /// <param name="zipPath">Full path of the zip file.</param>
        /// <exception cref="SongPackException">The file has an error, or it is too large.</exception>
        public static SongPack Open(string zipPath)
        {
            FileStream stream = null;
            SongPack pack = null;
            try
            {
                stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (stream.Length > MaxTotalBytes)
                    throw TooLarge();

                pack = new SongPack(new ZipArchive(stream, ZipArchiveMode.Read));
                pack.ReadFileList();
                pack.ReadSongs();
                return pack;
            }
            catch (Exception ex)
            {
                pack?.Dispose();
                stream?.Dispose();
                if (ex is InvalidDataException)
                    throw Damaged(ex);
                if (SafeFile.IsFileError(ex))
                    throw new SongPackException("The file cannot be opened.", ex);
                throw;
            }
        }

        /// <summary>Closes the zip file.</summary>
        public void Dispose()
        {
            _archive.Dispose();
        }

        /// <summary>Returns the songs that replace a different song with the same folder name. Ask the player first.</summary>
        /// <param name="chartsRoot">The folder of the installed charts.</param>
        /// <exception cref="SongPackException">The music would replace the music of a song that is not in this file.</exception>
        public List<SongPackSong> FindReplaced(string chartsRoot)
        {
            try
            {
                CheckOtherSongsKeepTheirMusic(chartsRoot);
                return _songs.Where(song => Replaces(chartsRoot, song)).ToList();
            }
            catch (InvalidDataException ex)
            {
                throw Damaged(ex);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                throw new SongPackException("The songs on this device cannot be read.", ex);
            }
        }

        /// <summary>
        /// Adds the songs to the charts folder. All files are written to a different folder first, so that a damaged
        /// file or a full disk changes no installed song.
        /// </summary>
        /// <param name="chartsRoot">The folder of the installed charts.</param>
        /// <param name="replace">True if the player agreed to replace the songs of <see cref="FindReplaced"/>.</param>
        /// <exception cref="SongPackException">The songs cannot be added.</exception>
        public void Install(string chartsRoot, bool replace = false)
        {
            if (FindReplaced(chartsRoot).Count > 0 && !replace)
                throw new SongPackException("Some of these songs are already on this device.");

            string incoming = Path.GetFullPath(chartsRoot).TrimEnd(Path.DirectorySeparatorChar) + ".incoming";
            try
            {
                DeleteFolder(incoming);

                // The music is before the charts, so that a new chart always has its music.
                List<string> files = MusicPaths().Concat(_songs.Select(song => song.ChartPath)).ToList();
                foreach (string file in files)
                    Extract(_files[file], ToFullPath(incoming, file));

                foreach (string file in files)
                    MoveOver(ToFullPath(incoming, file), ToFullPath(chartsRoot, file));

                foreach (SongPackSong song in _songs)
                    DeleteOtherCharts(ToFullPath(chartsRoot, song.ChartPath));
            }
            catch (InvalidDataException ex)
            {
                throw Damaged(ex);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                throw new SongPackException("The songs cannot be saved. Is there space on this device?", ex);
            }
            finally
            {
                TryDeleteFolder(incoming);
            }
        }

        /// <summary>Finds the files of the zip. It ignores folders and hidden files, such as the files that macOS adds.</summary>
        private void ReadFileList()
        {
            if (_archive.Entries.Count > MaxFiles)
                throw new SongPackException($"The file has too many files in it. The limit is {MaxFiles}.");

            var files = new List<(string[] parts, ZipArchiveEntry entry)>();
            foreach (ZipArchiveEntry entry in _archive.Entries)
            {
                string[] parts = entry.FullName.Replace('\\', '/').Split('/');
                if (!parts.Any(part => part.Length == 0 || part[0] == '.') && parts[0] != "__MACOSX")
                    files.Add((parts, entry));
            }

            // A person can put all the song folders in one folder before they make the zip.
            List<string[]> charts = files.Select(file => file.parts).Where(parts => IsChart(parts[parts.Length - 1])).ToList();
            bool hasOuterFolder = charts.Count > 0 && charts.All(parts => parts.Length == 3 && parts[0] == charts[0][0]);
            foreach ((string[] parts, ZipArchiveEntry entry) in files)
            {
                if (hasOuterFolder && parts[0] != charts[0][0])
                    continue;

                string path = string.Join("/", hasOuterFolder ? parts.Skip(1) : parts);
                if (_files.ContainsKey(path))
                    throw new SongPackException($"The file has '{path}' two times.");
                _files.Add(path, entry);
            }
        }

        private void ReadSongs()
        {
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in _files.Keys.Where(IsChart))
            {
                if (path.Split('/').Length != 2)
                    throw new SongPackException($"'{path}' must be in its own folder.");
                if (!folders.Add(FolderOf(path)))
                    throw new SongPackException($"The folder '{FolderOf(path)}' has more than one chart.");

                _songs.Add(ReadSong(path));
            }

            if (_songs.Count == 0)
                throw new SongPackException("There are no songs in this file.");

            foreach (string path in _songs.Select(song => song.ChartPath).Concat(MusicPaths()))
            {
                CheckNames(path);
                if (ContentBootstrapper.IsBundledFolder(FolderOf(path)))
                    throw new SongPackException($"The folder '{FolderOf(path)}' has the name of a song of the game. Use a different name.");
                TotalBytes += _files[path].Length;
            }

            if (TotalBytes > MaxTotalBytes)
                throw TooLarge();

            _songs.Sort((a, b) => a.Meta.Level != b.Meta.Level
                ? a.Meta.Level.CompareTo(b.Meta.Level)
                : string.Compare(a.Meta.Title, b.Meta.Title, StringComparison.OrdinalIgnoreCase));
        }

        private SongPackSong ReadSong(string chartPath)
        {
            string folder = FolderOf(chartPath);
            if (_files[chartPath].Length > MaxChartBytes)
                throw new SongPackException($"The chart in '{folder}' is too large.");

            Chart chart;
            try
            {
                using var buffer = new MemoryStream();
                CopyExact(_files[chartPath], buffer);
                buffer.Position = 0;
                using var reader = new StreamReader(buffer, Encoding.UTF8);
                chart = ChartParser.Parse(reader.ReadToEnd());
            }
            catch (RbChartException ex)
            {
                throw new SongPackException($"The chart in '{folder}' has an error. {ex.Message}", ex);
            }

            if (chart.Notes.Count > MaxNotes)
                throw new SongPackException($"The chart in '{folder}' has too many notes. The limit is {MaxNotes}.");

            string musicPath = ResolveMusicPath(folder, chart.Meta.AudioFile);
            if (musicPath == null || !_files.ContainsKey(musicPath))
                throw new SongPackException($"The music of '{folder}' is not in the file: '{chart.Meta.AudioFile}'");
            if (!IsMusic(musicPath))
                throw new SongPackException($"The music of '{folder}' must be a WAV, OGG, or MP3 file: '{chart.Meta.AudioFile}'");

            return new SongPackSong(folder, chart, chartPath, musicPath);
        }

        /// <summary>Returns the path of the music in the charts folder, or null if it is not in a folder there.</summary>
        private static string ResolveMusicPath(string folder, string audioFile)
        {
            var parts = new List<string> { folder };
            foreach (string part in audioFile.Split('/'))
            {
                if (part == ".." && parts.Count > 0)
                    parts.RemoveAt(parts.Count - 1);
                else if (part == "..")
                    return null;
                else if (part != ".")
                    parts.Add(part);
            }

            return parts.Count >= 2 ? string.Join("/", parts) : null;
        }

        /// <summary>Compares the name and the first bytes, so that a different type of file is not installed as music.</summary>
        private bool IsMusic(string path)
        {
            var start = new byte[4];
            int count = 0;
            using (Stream stream = _files[path].Open())
            {
                for (int read; count < start.Length && (read = stream.Read(start, count, start.Length - count)) > 0;)
                    count += read;
            }

            if (count < start.Length)
                return false;

            string text = Encoding.ASCII.GetString(start);
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav": return text == "RIFF";
                case ".ogg": return text == "OggS";
                case ".mp3": return text.StartsWith("ID3", StringComparison.Ordinal) || (start[0] == 0xFF && (start[1] & 0xE0) == 0xE0);
                default: return false;
            }
        }

        /// <summary>Stops names that some devices cannot use, or that lead to a different folder.</summary>
        private static void CheckNames(string path)
        {
            foreach (string name in path.Split('/'))
            {
                bool isValid = name.Length > 0 && name[0] != '.' && !name.EndsWith(".", StringComparison.Ordinal)
                    && name.Trim() == name && Encoding.UTF8.GetByteCount(name) <= MaxNameBytes
                    && !name.Any(c => char.IsControl(c) || InvalidNameChars.IndexOf(c) >= 0);
                if (!isValid)
                    throw new SongPackException($"The game cannot use this name: '{name}'");
            }
        }

        /// <summary>
        /// True if the notes or the speed of an installed chart are different in this file, so that its high score is not
        /// correct after the install. A new title, level, or audio offset does not change the notes.
        /// </summary>
        /// <param name="chartsRoot">The folder of the installed charts.</param>
        /// <param name="song">A song of this file.</param>
        public bool ChangesNotes(string chartsRoot, SongPackSong song)
        {
            string folder = Path.GetDirectoryName(ToFullPath(chartsRoot, song.ChartPath));
            string installed = Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + ChartSuffix).FirstOrDefault() : null;
            if (installed == null)
                return false;

            try
            {
                using var reader = new StreamReader(_files[song.ChartPath].Open(), Encoding.UTF8);
                return NotesOf(reader.ReadToEnd()) != NotesOf(File.ReadAllText(installed));
            }
            catch (RbChartException)
            {
                return true;
            }
        }

        /// <summary>Returns a text that is the same for two charts with the same notes and speed.</summary>
        private static string NotesOf(string json)
        {
            Chart chart = ChartParser.Parse(json);
            chart.Meta = new ChartMeta { Title = "-", Artist = "-", Charter = "-", AudioFile = "-", Difficulty = "-" };
            chart.Rival = null;
            chart.Timing.AudioOffsetMs = 0;
            return ChartWriter.ToJson(chart);
        }

        private bool Replaces(string chartsRoot, SongPackSong song)
        {
            string chartPath = ToFullPath(chartsRoot, song.ChartPath);
            if (Differs(song.MusicPath, chartsRoot) || Differs(song.ChartPath, chartsRoot))
                return true;

            string folder = Path.GetDirectoryName(chartPath);
            return Directory.Exists(folder) && Directory.GetFiles(folder, "*" + ChartSuffix).Any(file => !IsSamePath(file, chartPath));
        }

        private void CheckOtherSongsKeepTheirMusic(string chartsRoot)
        {
            List<string> changed = MusicPaths().Where(path => Differs(path, chartsRoot)).Select(path => ToFullPath(chartsRoot, path)).ToList();
            if (changed.Count == 0)
                return;

            var folders = new HashSet<string>(_songs.Select(song => song.Folder), StringComparer.OrdinalIgnoreCase);
            foreach (string directory in Directory.GetDirectories(chartsRoot).Where(directory => !folders.Contains(Path.GetFileName(directory))))
            {
                foreach (string chart in Directory.GetFiles(directory, "*" + ChartSuffix))
                {
                    string music = InstalledMusicPath(chart);
                    if (music != null && changed.Any(path => IsSamePath(path, music)))
                        throw new SongPackException($"The song in '{Path.GetFileName(directory)}' uses different music with the same name: '{Path.GetFileName(music)}'");
                }
            }
        }

        /// <summary>Returns the full path of the music of an installed chart, or null if the chart cannot be read.</summary>
        internal static string InstalledMusicPath(string chartPath)
        {
            try
            {
                return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(chartPath), ChartParser.Parse(File.ReadAllText(chartPath)).Meta.AudioFile));
            }
            catch (Exception ex) when (ex is RbChartException || ex is ArgumentException)
            {
                return null;
            }
        }

        /// <summary>True if the charts folder has a file with this path but with different content.</summary>
        private bool Differs(string path, string chartsRoot)
        {
            string installed = ToFullPath(chartsRoot, path);
            if (!File.Exists(installed))
                return false;

            using FileStream b = File.OpenRead(installed);
            if (b.Length != _files[path].Length)
                return true;

            using var a = new BufferedStream(_files[path].Open(), 65536);
            using var buffered = new BufferedStream(b, 65536);
            for (int next = a.ReadByte(); next >= 0; next = a.ReadByte())
            {
                if (next != buffered.ReadByte())
                    return true;
            }

            return buffered.ReadByte() >= 0;
        }

        private static void Extract(ZipArchiveEntry entry, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using FileStream file = File.Create(path);
            CopyExact(entry, file);
        }

        /// <summary>Copies a file of the zip. A zip can have a false size, so this stops when there is more data.</summary>
        private static void CopyExact(ZipArchiveEntry entry, Stream destination)
        {
            var buffer = new byte[65536];
            long total = 0;
            using Stream source = entry.Open();
            for (int read; (read = source.Read(buffer, 0, buffer.Length)) > 0;)
            {
                total += read;
                if (total > entry.Length)
                    break;
                destination.Write(buffer, 0, read);
            }

            if (total != entry.Length)
                throw new InvalidDataException($"The size of '{entry.FullName}' is not correct.");
        }

        private static void MoveOver(string source, string destination)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            SafeFile.Replace(destination, temp =>
            {
                File.Delete(temp);
                File.Move(source, temp);
            });
        }

        /// <summary>The game reads one chart in each folder, so the older chart of a replaced song must go.</summary>
        private static void DeleteOtherCharts(string chartPath)
        {
            foreach (string file in Directory.GetFiles(Path.GetDirectoryName(chartPath), "*" + ChartSuffix))
            {
                if (!IsSamePath(file, chartPath))
                    File.Delete(file);
            }
        }

        private static void DeleteFolder(string path)
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }

        private static void TryDeleteFolder(string path)
        {
            try
            {
                DeleteFolder(path);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                Debug.LogWarning($"SongPack: cannot delete '{path}': {ex.Message}");
            }
        }

        private IEnumerable<string> MusicPaths()
        {
            return _songs.Select(song => song.MusicPath).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsChart(string path) => path.EndsWith(ChartSuffix, StringComparison.OrdinalIgnoreCase);

        private static string FolderOf(string path) => path.Split('/')[0];

        private static string ToFullPath(string root, string path) => Path.GetFullPath(Path.Combine(root, path));

        internal static bool IsSamePath(string a, string b) => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

        private static SongPackException TooLarge() => new SongPackException($"The file is too large. The limit is {MaxTotalBytes / (1024 * 1024)} MB.");

        private static SongPackException Damaged(Exception cause) => new SongPackException("The file is damaged, or it is not a zip file.", cause);
    }
}

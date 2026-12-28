using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using NUnit.Framework;
using ReflecBeatSimulator.EditorTools;
using ReflecBeatSimulator.Gameplay;

namespace ReflecBeatSimulator.Tests.EditMode
{
    public class SongPackTests
    {
        private static readonly byte[] Wav = Encoding.ASCII.GetBytes("RIFF music of the song");
        private static readonly byte[] OtherWav = Encoding.ASCII.GetBytes("RIFF music that is different");
        private const string Note = @"{ ""tick"": 960, ""type"": ""tap"", ""x"": 0.5 }";

        private string _temp;
        private string _zip;
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "rb-pack-" + Path.GetRandomFileName());
            _zip = Path.Combine(_temp, "songs.zip");
            _root = Path.Combine(_temp, "charts");
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_temp, recursive: true);
        }

        private static byte[] Chart(string title, string audioFile, int level = 1, string notes = Note)
        {
            return Encoding.UTF8.GetBytes($@"{{ ""version"": 1,
                ""meta"": {{ ""title"": ""{title}"", ""artist"": ""A"", ""charter"": ""C"", ""audioFile"": ""{audioFile}"", ""difficulty"": ""EASY"", ""level"": {level} }},
                ""timing"": {{ ""ppq"": 480, ""audioOffsetMs"": 0, ""bpmChanges"": [{{ ""tick"": 0, ""bpm"": 120 }}] }},
                ""notes"": [{notes}] }}");
        }

        private void MakeZip(params (string name, byte[] data)[] files)
        {
            File.Delete(_zip);
            using ZipArchive archive = ZipFile.Open(_zip, ZipArchiveMode.Create);
            foreach ((string name, byte[] data) in files)
            {
                using Stream stream = archive.CreateEntry(name).Open();
                stream.Write(data, 0, data.Length);
            }
        }

        private void MakeTwoLevels(string prefix = "")
        {
            MakeZip((prefix + "comets-hard/hard.rbchart.json", Chart("Comets (Hard)", "../comets-music/comets.wav", 7)),
                (prefix + "comets/comets.rbchart.json", Chart("Comets", "../comets-music/comets.wav", 4)),
                (prefix + "comets-music/comets.wav", Wav));
        }

        private void Install(bool replace = false)
        {
            using SongPack pack = SongPack.Open(_zip);
            pack.Install(_root, replace);
        }

        [TestCase(Note, 1, 0, false)]
        [TestCase(Note, 5, 30, false)]
        [TestCase(@"{ ""tick"": 960, ""type"": ""tap"", ""x"": 0.6 }", 1, 0, true)]
        [TestCase(Note + @", { ""tick"": 1440, ""type"": ""tap"", ""x"": 0.5 }", 1, 0, true)]
        public void KnowsIfTheNotesOfASongChange(string notes, int level, int offset, bool expected)
        {
            Write("song/old-name.rbchart.json", Chart("Old", "a.wav"));
            string chart = Encoding.UTF8.GetString(Chart("New", "a.wav", level, notes)).Replace(@"""audioOffsetMs"": 0", $@"""audioOffsetMs"": {offset}");
            MakeZip(("song/a.rbchart.json", Encoding.UTF8.GetBytes(chart)), ("song/a.wav", Wav), ("new/n.rbchart.json", Chart("N", "../song/a.wav")));

            using SongPack pack = SongPack.Open(_zip);

            Assert.That(pack.ChangesNotes(_root, pack.Songs.Single(s => s.Folder == "song")), Is.EqualTo(expected));
            Assert.That(pack.ChangesNotes(_root, pack.Songs.Single(s => s.Folder == "new")), Is.False, "A new song has no old notes.");
        }

        [Test]
        public void RemovesTheMusicWithTheLastSongThatUsesIt()
        {
            MakeTwoLevels();
            Install();

            InstalledSongs.Remove(_root, Path.Combine(_root, "comets"));
            Assert.That(InstalledFiles(), Is.EqualTo(new[] { "charts/comets-hard/hard.rbchart.json", "charts/comets-music/comets.wav" }));

            InstalledSongs.Remove(_root, Path.Combine(_root, "comets-hard"));
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
        }

        [Test]
        public void KeepsMusicInTheRemovedFolderThatADifferentSongUses()
        {
            Write("song/a.rbchart.json", Chart("A", "a.wav"));
            Write("song/a.wav", Wav);
            Write("song/notes.txt", Wav);
            Write("song-hard/b.rbchart.json", Chart("B", "../song/a.wav"));

            InstalledSongs.Remove(_root, Path.Combine(_root, "song"));
            Assert.That(InstalledFiles(), Is.EqualTo(new[] { "charts/song-hard/b.rbchart.json", "charts/song/a.wav", "charts/song/notes.txt" }));

            InstalledSongs.Remove(_root, Path.Combine(_root, "song-hard"));
            Assert.That(InstalledFiles(), Is.EqualTo(new[] { "charts/song/notes.txt" }), "Only the player can delete other files.");
        }

        [TestCase("../../outside.wav")]
        [TestCase("../outside.wav")]
        [TestCase("../lantern-waltz-music/lantern-waltz.wav")]
        [TestCase("../a/b/deep.wav")]
        public void RemoveKeepsMusicThatIsNotInAFolderOfThePlayer(string audioFile)
        {
            string music = Path.GetFullPath(Path.Combine(_root, "song", audioFile));
            Directory.CreateDirectory(Path.GetDirectoryName(music));
            File.WriteAllBytes(music, Wav);
            Write("song/a.rbchart.json", Chart("A", audioFile));

            InstalledSongs.Remove(_root, Path.Combine(_root, "song"));

            Assert.That(File.Exists(music), Is.True);
            Assert.That(Directory.Exists(Path.Combine(_root, "song")), Is.False);
        }

        [Test]
        public void RemovesASongThatCannotBeRead()
        {
            Write("song/a.rbchart.json", Wav);
            InstalledSongs.Remove(_root, Path.Combine(_root, "song"));
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
        }

        [TestCase("charts/lantern-waltz")]
        [TestCase("charts/tutorial")]
        [TestCase("charts")]
        [TestCase("other/song")]
        [TestCase("charts/song/inner")]
        public void DoesNotRemoveOtherFolders(string folder)
        {
            string directory = Path.Combine(_temp, folder);
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "a.rbchart.json"), Chart("A", "a.wav"));

            Assert.Throws<SongPackException>(() => InstalledSongs.Remove(_root, directory));
            Assert.That(File.Exists(Path.Combine(directory, "a.rbchart.json")), Is.True);
        }

        [TestCase("tutorial", false)]
        [TestCase("night-relay-hard", false)]
        [TestCase("comets", true)]
        public void KnowsWhichSongsThePlayerAdded(string folder, bool expected)
        {
            Assert.That(InstalledSongs.IsAdded(Path.Combine(_root, folder)), Is.EqualTo(expected));
        }

        private void AssertRejected(string message)
        {
            var ex = Assert.Throws<SongPackException>(() => SongPack.Open(_zip).Dispose());
            Assert.That(ex.Message, Does.Contain(message));
        }

        private void Write(string path, byte[] data)
        {
            string full = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, data);
        }

        private byte[] Read(string path) => File.ReadAllBytes(Path.Combine(_root, path));

        private string[] InstalledFiles() => Directory.GetFiles(_temp, "*", SearchOption.AllDirectories)
            .Where(file => file != _zip)
            .Select(file => file.Substring(_temp.Length + 1).Replace('\\', '/')).OrderBy(file => file, StringComparer.Ordinal).ToArray();

        [TestCase("")]
        [TestCase("my songs/")]
        public void InstallsAllLevelsWithTheirMusic(string outerFolder)
        {
            MakeTwoLevels(outerFolder);

            using (SongPack pack = SongPack.Open(_zip))
            {
                Assert.That(pack.Songs.Select(s => s.Meta.Title), Is.EqualTo(new[] { "Comets", "Comets (Hard)" }));
                Assert.That(pack.FindReplaced(_root), Is.Empty);
                Assert.That(InstalledFiles(), Is.Empty, "Open must not write a file.");
                pack.Install(_root);
            }

            Assert.That(InstalledFiles(), Is.EqualTo(new[] { "charts/comets-hard/hard.rbchart.json", "charts/comets-music/comets.wav", "charts/comets/comets.rbchart.json" }));
            Assert.That(Read("comets-music/comets.wav"), Is.EqualTo(Wav));
            Assert.That(SongListEntry.ReadSorted(Directory.GetDirectories(_root).Where(d => !d.EndsWith("music"))).Select(s => s.Title),
                Is.EqualTo(new[] { "Comets", "Comets (Hard)" }));
            string music = ChartLoader.ResolveAudioPath(Path.Combine(_root, "comets"), "../comets-music/comets.wav");
            Assert.That(File.Exists(music), Is.True);
        }

        [Test]
        public void InstallsOnlyChartsAndTheirMusic()
        {
            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav")), ("song/a.wav", Wav), ("song/readme.txt", Wav), ("other/tool.exe", Wav),
                ("__MACOSX/song/._a.rbchart.json", Wav), ("song/.hidden", Wav), ("../outside.txt", Wav), ("/absolute.txt", Wav));

            Install();

            Assert.That(InstalledFiles(), Is.EqualTo(new[] { "charts/song/a.rbchart.json", "charts/song/a.wav" }));
        }

        [TestCase("../../outside.wav")]
        [TestCase("../outside.wav")]
        [TestCase("/outside.wav")]
        [TestCase("missing.wav")]
        [TestCase("..")]
        public void RejectsMusicThatIsNotInTheFile(string audioFile)
        {
            MakeZip(("song/a.rbchart.json", Chart("A", audioFile)), ("song/a.wav", Wav), ("../outside.wav", Wav), ("outside.wav", Wav));
            AssertRejected("music");
        }

        [TestCase("../a.rbchart.json")]
        [TestCase("../../charts/a.rbchart.json")]
        [TestCase("/song/a.rbchart.json")]
        [TestCase("..\\song\\a.rbchart.json")]
        public void AChartOutsideTheFolderIsNotASong(string name)
        {
            MakeZip((name, Chart("A", "a.wav")), ("a.wav", Wav));
            AssertRejected("no songs");
        }

        [TestCase("C:/a.rbchart.json", "a.wav")]
        [TestCase("so|ng/a.rbchart.json", "a.wav")]
        [TestCase("song./a.rbchart.json", "a.wav")]
        [TestCase("song/a\u0001.rbchart.json", "a.wav")]
        public void RejectsNamesThatADeviceCannotUse(string name, string music)
        {
            MakeZip((name, Chart("A", music)), (name.Split('/')[0] + "/" + music, Wav));
            AssertRejected("name");
        }

        [Test]
        public void RejectsFilesThatAreNotSongs()
        {
            File.WriteAllText(_zip, "This is not a zip file.");
            AssertRejected("damaged");

            MakeZip(("readme.txt", Wav));
            AssertRejected("no songs");

            MakeZip(("a.rbchart.json", Chart("A", "a.wav")), ("a.wav", Wav));
            AssertRejected("own folder");

            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav")), ("song/b.rbchart.json", Chart("B", "a.wav")), ("song/a.wav", Wav));
            AssertRejected("more than one chart");

            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav")), ("song/a.wav", Wav), ("SONG/A.wav", Wav));
            AssertRejected("two times");

            MakeZip(("song/a.rbchart.json", Encoding.UTF8.GetBytes("{ }")), ("song/a.wav", Wav));
            AssertRejected("The chart in 'song' has an error");

            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav")), ("song/a.wav", Encoding.ASCII.GetBytes("MZ program")));
            AssertRejected("must be a WAV, OGG, or MP3");
        }

        [Test]
        public void RejectsAMissingFile()
        {
            AssertRejected("cannot be opened");
        }

        [Test]
        public void RejectsWhatIsTooLarge()
        {
            MakeZip(("song/a.rbchart.json", new byte[SongPack.MaxChartBytes + 1]), ("song/a.wav", Wav));
            AssertRejected("too large");

            string notes = string.Join(",", Enumerable.Repeat(Note, SongPack.MaxNotes + 1));
            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav", notes: notes)), ("song/a.wav", Wav));
            AssertRejected("too many notes");

            MakeZip(Enumerable.Range(0, SongPack.MaxFiles + 1).Select(i => ($"song/{i}.txt", new byte[0])).ToArray());
            AssertRejected("too many files");
        }

        /// <summary>A small zip can say that it is small, and then unpack to a very large file.</summary>
        [Test]
        public void AFalseSizeInstallsNothing()
        {
            var music = new byte[500000];
            Array.Copy(Wav, music, Wav.Length);
            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav")), ("song/a.wav", music));
            byte[] zip = File.ReadAllBytes(_zip);
            byte[] size = BitConverter.GetBytes(music.Length);
            for (int i = 0; i + 4 <= zip.Length; i++)
            {
                if (zip.Skip(i).Take(4).SequenceEqual(size))
                    BitConverter.GetBytes(1000).CopyTo(zip, i);
            }
            File.WriteAllBytes(_zip, zip);

            var ex = Assert.Throws<SongPackException>(() => Install());
            Assert.That(ex.Message, Does.Contain("damaged"));
            Assert.That(InstalledFiles(), Is.Empty);
        }

        [TestCase("night-relay/a.rbchart.json", "a.wav", "night-relay/a.wav")]
        [TestCase("NIGHT-RELAY/a.rbchart.json", "a.wav", "NIGHT-RELAY/a.wav")]
        [TestCase("song/a.rbchart.json", "../night-relay-music/night-relay.wav", "night-relay-music/night-relay.wav")]
        public void NeverChangesASongOfTheGame(string chart, string audioFile, string music)
        {
            MakeZip((chart, Chart("A", audioFile)), (music, Wav));
            AssertRejected("a song of the game");
        }

        [Test]
        public void AsksBeforeItReplacesASong()
        {
            MakeTwoLevels();
            Install();
            using (SongPack same = SongPack.Open(_zip))
                Assert.That(same.FindReplaced(_root), Is.Empty, "The same file again changes nothing.");

            MakeZip(("comets/new-name.rbchart.json", Chart("Comets 2", "../comets-2/comets.wav")), ("comets-2/comets.wav", OtherWav));
            using (SongPack pack = SongPack.Open(_zip))
            {
                Assert.That(pack.FindReplaced(_root).Select(s => s.Folder), Is.EqualTo(new[] { "comets" }));
                Assert.Throws<SongPackException>(() => pack.Install(_root));
                Assert.That(File.Exists(Path.Combine(_root, "comets/comets.rbchart.json")), Is.True);
                pack.Install(_root, replace: true);
            }

            Assert.That(Directory.GetFiles(Path.Combine(_root, "comets")).Select(Path.GetFileName), Is.EqualTo(new[] { "new-name.rbchart.json" }));
            Assert.That(Read("comets-music/comets.wav"), Is.EqualTo(Wav), "The hard level uses this music.");
        }

        [Test]
        public void DoesNotReplaceTheMusicOfAnotherSong()
        {
            Write("mine/mine.rbchart.json", Chart("Mine", "../music/song.wav"));
            Write("music/song.wav", OtherWav);
            MakeZip(("theirs/a.rbchart.json", Chart("Theirs", "../music/song.wav")), ("music/song.wav", Wav));

            var ex = Assert.Throws<SongPackException>(() => Install(replace: true));

            Assert.That(ex.Message, Does.Contain("mine"));
            Assert.That(Read("music/song.wav"), Is.EqualTo(OtherWav));
            Assert.That(Directory.Exists(Path.Combine(_root, "theirs")), Is.False);
        }

        [Test]
        public void AProblemWithTheDiskChangesNoSong()
        {
            MakeTwoLevels();
            Install();
            string[] before = InstalledFiles();
            MakeZip(("comets/comets.rbchart.json", Chart("New", "a.wav")), ("comets/a.wav", OtherWav));
            File.WriteAllText(_root + ".incoming", "A file here stops the folder.");

            var ex = Assert.Throws<SongPackException>(() => Install(replace: true));

            Assert.That(ex.Message, Does.Contain("cannot be saved"));
            File.Delete(_root + ".incoming");
            Assert.That(InstalledFiles(), Is.EqualTo(before));
            Assert.That(SongListEntry.ReadSorted(new[] { Path.Combine(_root, "comets") })[0].Title, Is.EqualTo("Comets"));
        }

        [Test]
        public void RemovesFilesOfAnInstallThatStopped()
        {
            Directory.CreateDirectory(_root + ".incoming");
            File.WriteAllText(_root + ".incoming/old.wav", "old");
            MakeTwoLevels();

            Install();

            Assert.That(Directory.Exists(_root + ".incoming"), Is.False);
            Assert.That(InstalledFiles().Length, Is.EqualTo(3));
        }

        [Test]
        public void ShowsProblemsButCanInstall()
        {
            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav", notes: Note + "," + Note)), ("song/a.wav", Wav));

            using (SongPack pack = SongPack.Open(_zip))
                Assert.That(pack.Songs[0].Problems, Is.Not.Empty);

            Install();
            Assert.That(InstalledFiles().Length, Is.EqualTo(2));
        }

        /// <summary>The worst charts within the limits must not stop the game for a long time.</summary>
        [TestCase(0, false)]
        [TestCase(0, true)]
        [TestCase(480, false)]
        [TestCase(1, true)]
        public void ChecksTheWorstChartQuickly(int step, bool isLong)
        {
            IEnumerable<string> notes = Enumerable.Range(0, SongPack.MaxNotes).Select(i =>
                $@"{{ ""tick"": {960 + i * step}, ""type"": ""{(isLong ? "long" : "tap")}"", ""x"": 0.{1000 + i * 7919 % 8000}{(isLong ? @", ""durationTicks"": 4000000" : "")} }}");
            MakeZip(("song/a.rbchart.json", Chart("A", "a.wav", notes: string.Join(",", notes))), ("song/a.wav", Wav));

            Stopwatch watch = Stopwatch.StartNew();
            using (SongPack pack = SongPack.Open(_zip))
                Assert.That(pack.Songs.Count, Is.EqualTo(1));
            TestContext.WriteLine($"{watch.ElapsedMilliseconds} ms");
            Assert.That(watch.ElapsedMilliseconds, Is.LessThan(10000));
        }

        [Test]
        public void ExportsAllLevelsOfASong()
        {
            Write("comets/comets.rbchart.json", Chart("Comets", "../comets-music/comets.wav", 4));
            Write("comets-hard/hard.rbchart.json", Chart("Comets (Hard)", "../comets-music/comets.wav", 7));
            Write("comets-music/comets.wav", Wav);
            Write("copy/copy.rbchart.json", Chart("Copy", "beat.wav", 5));
            Write("copy/beat.wav", Wav);
            Write("different/a.rbchart.json", Chart("Different", "a.wav"));
            Write("different/a.wav", OtherWav);
            Write("bad/a.rbchart.json", Encoding.UTF8.GetBytes("bad"));
            Write("tutorial/tutorial.rbchart.json", Chart("Bundled", "tutorial.wav"));
            Write("tutorial/tutorial.wav", Wav);

            List<string> titles = SongPackExporter.Export(Path.Combine(_root, "comets-hard"), _zip, out string error);

            Assert.That(error, Is.Null);
            Assert.That(titles, Is.EqualTo(new[] { "Comets", "Copy", "Comets (Hard)" }));
            _root = Path.Combine(_temp, "device");
            Directory.CreateDirectory(_root);
            Install();
            Assert.That(Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Length, Is.EqualTo(5));
        }

        [Test]
        public void AFailedExportKeepsTheOldFile()
        {
            File.WriteAllText(_zip, "old export");
            Write("tutorial/tutorial.rbchart.json", Chart("Bundled", "tutorial.wav"));
            Write("tutorial/tutorial.wav", Wav);
            Write("silent/a.rbchart.json", Chart("No music", "a.wav"));

            Assert.That(SongPackExporter.Export(Path.Combine(_root, "tutorial"), _zip, out string bundled), Is.Null);
            Assert.That(bundled, Does.Contain("a song of the game"));
            Assert.That(SongPackExporter.Export(Path.Combine(_root, "silent"), _zip, out string silent), Is.Null);
            Assert.That(silent, Is.Not.Empty);
            Assert.That(File.ReadAllText(_zip), Is.EqualTo("old export"));
            Assert.That(Directory.GetFiles(_temp).Length, Is.EqualTo(1));
        }
    }
}

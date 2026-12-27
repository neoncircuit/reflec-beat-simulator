using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace ReflecBeatSimulator.Tests.EditMode
{
    /// <summary>Checks the order of the song list.</summary>
    public class SongListEntryTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Application.temporaryCachePath, "song-list-test");
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_root, recursive: true);
        }

        private string AddChart(string folder, string json)
        {
            string directory = Path.Combine(_root, folder);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, folder + ".rbchart.json"), json);
            return directory;
        }

        private string AddSong(string folder, string title, int level)
        {
            return AddChart(folder, "{ \"version\": 1, \"meta\": { \"title\": \"" + title + "\", \"artist\": \"A\", \"charter\": \"C\", "
                + "\"audioFile\": \"a.wav\", \"difficulty\": \"EASY\", \"level\": " + level + " }, "
                + "\"timing\": { \"ppq\": 480, \"audioOffsetMs\": 0, \"bpmChanges\": [{ \"tick\": 0, \"bpm\": 120 }] }, "
                + "\"notes\": [{ \"tick\": 0, \"type\": \"tap\", \"x\": 0.5 }] }");
        }

        [Test]
        public void TheEasiestSongIsFirstAndThenTheTitleDecides()
        {
            var folders = new[] { AddSong("a", "Hard", 10), AddSong("b", "beta", 2), AddSong("c", "Alpha", 2), AddSong("d", "Easy", 1) };

            List<SongListEntry> songs = SongListEntry.ReadSorted(folders);

            Assert.That(songs.Select(s => s.Title), Is.EqualTo(new[] { "Easy", "Alpha", "beta", "Hard" }));
            Assert.That(songs.Select(s => s.Directory), Is.EqualTo(new[] { folders[3], folders[2], folders[1], folders[0] }));
            Assert.That(songs[0].Level, Is.EqualTo(1));
            Assert.That(songs[0].Artist, Is.EqualTo("A"));
        }

        [Test]
        public void ASongThatCannotBeReadIsLastWithItsFolderName()
        {
            string broken = AddChart("broken", "{ not a chart");
            string good = AddSong("good", "Zeta", 99);
            LogAssert.Expect(LogType.Warning, new Regex("cannot read the chart"));

            List<SongListEntry> songs = SongListEntry.ReadSorted(new[] { broken, good });

            Assert.That(songs.Select(s => s.Title), Is.EqualTo(new[] { "Zeta", "broken" }));
            Assert.That(songs[1].Level, Is.Null);
        }

        [Test]
        public void TheBundledSongsGoFromEasyToHard()
        {
            string root = Path.Combine(Application.streamingAssetsPath, "charts");

            List<SongListEntry> songs = SongListEntry.ReadSorted(
                Directory.GetDirectories(root).Where(folder => Directory.GetFiles(folder, "*.rbchart.json").Length > 0));

            Assert.That(songs.Select(s => Path.GetFileName(s.Directory)),
                Is.EqualTo(new[] { "tutorial", "lantern-waltz-easy", "morning-kites-easy", "night-relay-easy", "signal-drift-easy", "lantern-waltz", "morning-kites", "night-relay", "signal-drift", "lantern-waltz-hard", "morning-kites-hard", "signal-drift-hard", "night-relay-hard" }));
        }
    }
}

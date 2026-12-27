using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;

namespace ReflecBeatSimulator.Tests.EditMode
{
    /// <summary>Checks the charts that ship with the game.</summary>
    public class BundledChartTests
    {
        private static readonly string[] AllTypes =
        {
            NoteType.Tap, NoteType.Long, NoteType.Vertical, NoteType.Top, NoteType.BigBang
        };

        private const string SharedMusic = "../signal-drift-music/signal-drift.wav";

        private const string SharedWaltz = "../lantern-waltz-music/lantern-waltz.wav";

        private const string SharedRelay = "../night-relay-music/night-relay.wav";

        private static string OldSignalDrift =>
            Path.Combine(Application.dataPath, "Tests/EditMode/Fixtures/signal-drift-before-phrases.json");

        private static string Root => Path.Combine(Application.streamingAssetsPath, "charts");

        private static Chart Load(string name)
        {
            return ChartParser.Parse(File.ReadAllText(Path.Combine(Root, name, name + ".rbchart.json")));
        }

        [Test]
        public void BundledFileListMatchesStreamingAssets()
        {
            string[] onDisk = Directory.GetFiles(Root, "*", SearchOption.AllDirectories)
                .Where(path => !path.EndsWith(".meta"))
                .Select(path => path.Substring(Root.Length + 1).Replace('\\', '/'))
                .ToArray();

            Assert.That(ContentBootstrapper.BundledFiles, Is.EquivalentTo(onDisk));
        }

        [TestCase("tutorial", "tutorial.wav")]
        [TestCase("lantern-waltz", SharedWaltz)]
        [TestCase("lantern-waltz-easy", SharedWaltz)]
        [TestCase("lantern-waltz-hard", SharedWaltz)]
        [TestCase("signal-drift", SharedMusic)]
        [TestCase("signal-drift-easy", SharedMusic)]
        [TestCase("signal-drift-hard", SharedMusic)]
        [TestCase("night-relay", SharedRelay)]
        [TestCase("night-relay-easy", SharedRelay)]
        [TestCase("night-relay-hard", SharedRelay)]
        [TestCase("morning-kites-easy", "../morning-kites-music/morning-kites.wav")]
        [TestCase("morning-kites", "../morning-kites-music/morning-kites.wav")]
        [TestCase("morning-kites-hard", "../morning-kites-music/morning-kites.wav")]
        public void ChartParsesAndAudioIsLongerThanTheNotes(string name, string audioFile)
        {
            Chart chart = Load(name);
            Assert.That(chart.Meta.AudioFile, Is.EqualTo(audioFile));

            double lastNote = chart.Notes.Max(n => n.Type == NoteType.Long ? n.EndTimeSec : n.TimeSec);
            Assert.That(WavSeconds(Path.Combine(Root, name, audioFile)), Is.GreaterThan(lastNote));
        }

        [Test]
        public void TutorialIntroducesOneNoteTypeAtATime()
        {
            Chart chart = Load("tutorial");
            string[] order = chart.Notes.OrderBy(n => n.Tick).Select(n => n.Type).Distinct().ToArray();
            Assert.That(order, Is.EqualTo(AllTypes));
            Assert.That(chart.Notes.Any(n => n.IsRival), Is.False);

            // Five sections of four measures start at measure 2.
            for (int i = 0; i < AllTypes.Length; i++)
            {
                int start = (2 + 4 * i) * 4 * Constants.Ppq;
                int end = start + 16 * Constants.Ppq;
                IEnumerable<string> types = chart.Notes.Where(n => n.Tick >= start && n.Tick < end).Select(n => n.Type);
                Assert.That(types, Is.Not.Empty.And.All.EqualTo(AllTypes[i]));
            }
        }

        [Test]
        public void SignalDriftHasATempoChangeRivalNotesAndAllNoteTypes()
        {
            Chart chart = Load("signal-drift");
            Assert.That(chart.Timing.BpmChanges.Count, Is.EqualTo(2));
            Assert.That(chart.Notes.Count(n => n.IsRival), Is.GreaterThan(0));
            Assert.That(chart.Notes.Any(n => n.IsGold && n.IsRival), Is.True);
            // Gold notes show the wall bounce, so the player must see them in the full song.
            Assert.That(chart.Notes.Count(n => n.IsGold && !n.IsRival), Is.GreaterThanOrEqualTo(10));
            Assert.That(chart.Notes.Where(n => !n.IsRival).Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
        }

        [TestCase("tutorial")]
        [TestCase("signal-drift")]
        [TestCase("signal-drift-easy")]
        [TestCase("signal-drift-hard")]
        [TestCase("lantern-waltz")]
        public void OnlyUneditedOldChartsAreReplaced(string name)
        {
            string current = File.ReadAllText(Path.Combine(Root, name, name + ".rbchart.json")).Replace("\r\n", "\n");
            Assert.That(ContentBootstrapper.IsOldBundledChart(current), Is.False);

            foreach (string old in OldVersions(name, current))
            {
                Assert.That(ContentBootstrapper.IsOldBundledChart(old), Is.True);
                Assert.That(ContentBootstrapper.IsOldBundledChart(old.Replace("\n", "\r\n")), Is.True);
                Assert.That(ContentBootstrapper.IsOldBundledChart(old + " "), Is.False, "An edited chart must stay.");
            }
        }

        [Test]
        public void AnOldChartIsReplacedWithItsMusic()
        {
            string dest = Path.Combine(Application.temporaryCachePath, "old-charts-test");
            string chart = Path.Combine(dest, "tutorial", "tutorial.rbchart.json");
            try
            {
                foreach (string file in ContentBootstrapper.BundledFiles)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(dest, file)));
                    File.Copy(Path.Combine(Root, file), Path.Combine(dest, file), overwrite: true);
                }

                Assert.That(ContentBootstrapper.FilesToCopy(dest), Is.Empty);

                File.WriteAllText(chart, File.ReadAllText(chart).Replace(", \"gold\": true", string.Empty));
                Assert.That(ContentBootstrapper.FilesToCopy(dest),
                    Is.EqualTo(new[] { "tutorial/tutorial.wav", "tutorial/tutorial.rbchart.json" }), "The music must be first.");

                File.AppendAllText(chart, " ");
                Assert.That(ContentBootstrapper.FilesToCopy(dest), Is.Empty, "An edited chart must stay.");

                File.Delete(chart);
                Assert.That(ContentBootstrapper.FilesToCopy(dest), Is.EqualTo(new[] { "tutorial/tutorial.rbchart.json" }));
            }
            finally
            {
                if (Directory.Exists(dest))
                    Directory.Delete(dest, recursive: true);
            }
        }

        /// <summary>An installation from before the shared music gets the new file, and loses only music that is not used.</summary>
        [TestCase("not edited", true)]
        [TestCase("edited chart", false)]
        [TestCase("broken chart", false)]
        [TestCase("no chart", false)]
        [TestCase("other music", false)]
        public void OnlyUnusedOldMusicIsRemoved(string state, bool removed)
        {
            string dest = Path.Combine(Application.temporaryCachePath, "unused-music-test");
            string music = Path.Combine(dest, "signal-drift-easy", "signal-drift-easy.wav");
            string chart = Path.Combine(dest, "signal-drift-easy", "signal-drift-easy.rbchart.json");
            string shared = Path.Combine(dest, "signal-drift-music", "signal-drift.wav");
            string current = File.ReadAllText(Path.Combine(Root, "signal-drift-easy", "signal-drift-easy.rbchart.json"));
            string old = current.Replace(SharedMusic, "signal-drift-easy.wav");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(music));
                File.Copy(Path.Combine(Root, "signal-drift-music", "signal-drift.wav"), music);
                File.WriteAllText(chart, old);
                ContentBootstrapper.RemoveUnusedMusic(dest);
                Assert.That(File.Exists(music), Is.True, "The old chart uses its music.");

                switch (state)
                {
                    case "edited chart": File.WriteAllText(chart, old + " "); break;
                    case "broken chart": File.WriteAllText(chart, "{"); break;
                    case "no chart": File.Delete(chart); break;
                    case "other music": File.WriteAllText(music, "my music"); break;
                }

                // The same steps as an update.
                foreach (string file in ContentBootstrapper.FilesToCopy(dest))
                {
                    if (state == "no chart" && file.EndsWith(".json"))
                        continue;

                    Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(dest, file)));
                    File.Copy(Path.Combine(Root, file), Path.Combine(dest, file), overwrite: true);
                }
                ContentBootstrapper.RemoveUnusedMusic(dest);

                Assert.That(File.Exists(music), Is.EqualTo(!removed));
                Assert.That(File.Exists(shared), Is.True);
                if (state == "edited chart")
                    Assert.That(File.ReadAllText(chart), Is.EqualTo(old + " "));
            }
            finally
            {
                if (Directory.Exists(dest))
                    Directory.Delete(dest, recursive: true);
            }
        }

        /// <summary>Music can be in a folder next to the chart, but not outside the folder of all charts.</summary>
        [TestCase("a.wav", true)]
        [TestCase("sub/a.wav", true)]
        [TestCase("../other/a.wav", true)]
        [TestCase("../../a.wav", false)]
        [TestCase("../../charts-2/a.wav", false)]
        [TestCase("/etc/a.wav", false)]
        [TestCase("..", false)]
        public void MusicMustBeInTheChartsFolder(string audioFile, bool isAllowed)
        {
            string directory = Path.Combine(Application.temporaryCachePath, "charts", "song");
            if (isAllowed)
                Assert.That(ChartLoader.ResolveAudioPath(directory, audioFile), Is.EqualTo(Path.GetFullPath(Path.Combine(directory, audioFile))));
            else
                Assert.That(() => ChartLoader.ResolveAudioPath(directory, audioFile), Throws.InvalidOperationException);
        }

        private const string RetiredChart = "{\n  \"version\": 1,\n  \"meta\": {\n    \"title\": \"M2 Demo\",\n    \"artist\": \"Original\",\n"
            + "    \"charter\": \"simulator\",\n    \"audioFile\": \"PlaceholderBeat.wav\",\n    \"difficulty\": \"EASY\",\n    \"level\": 1\n  },\n"
            + "  \"timing\": {\n    \"ppq\": 480,\n    \"audioOffsetMs\": 0,\n    \"bpmChanges\": [\n      { \"tick\": 0, \"bpm\": 120 }\n    ]\n  },\n"
            + "  \"notes\": [\n    { \"tick\": 960, \"type\": \"tap\", \"x\": 0.25 },\n    { \"tick\": 1440, \"type\": \"tap\", \"x\": 0.42 },\n"
            + "    { \"tick\": 1920, \"type\": \"tap\", \"x\": 0.58 },\n    { \"tick\": 2400, \"type\": \"tap\", \"x\": 0.75 },\n"
            + "    { \"tick\": 2880, \"type\": \"long\", \"x\": 0.33, \"durationTicks\": 960 },\n    { \"tick\": 3840, \"type\": \"vertical\", \"x\": 0.66 },\n"
            + "    { \"tick\": 4320, \"type\": \"top\", \"zone\": 0 },\n    { \"tick\": 4800, \"type\": \"top\", \"zone\": 2 },\n"
            + "    { \"tick\": 5280, \"type\": \"bigbang\" },\n    { \"tick\": 5760, \"type\": \"tap\", \"x\": 0.5 },\n"
            + "    { \"tick\": 6240, \"type\": \"tap\", \"x\": 0.2 },\n    { \"tick\": 6720, \"type\": \"tap\", \"x\": 0.8 }\n  ]\n}\n";

        /// <summary>The retired song goes away, but nothing that the player changed or added.</summary>
        [TestCase("not changed", true)]
        [TestCase("Windows line ends", true)]
        [TestCase("only the music", true)]
        [TestCase("edited chart", false)]
        [TestCase("other music", false)]
        [TestCase("extra file", false)]
        [TestCase("extra folder", false)]
        public void OnlyAnUnchangedRetiredSongIsRemoved(string state, bool removed)
        {
            string dest = Path.Combine(Application.temporaryCachePath, "retired-song-test");
            string demo = Path.Combine(dest, "demo");
            string chart = Path.Combine(demo, "demo.rbchart.json");
            string music = Path.Combine(demo, "PlaceholderBeat.wav");
            string otherSong = Path.Combine(dest, "my-song", "my-song.rbchart.json");
            try
            {
                Directory.CreateDirectory(demo);
                Directory.CreateDirectory(Path.GetDirectoryName(otherSong));
                File.WriteAllText(otherSong, RetiredChart);
                File.WriteAllText(chart, state == "Windows line ends" ? RetiredChart.Replace("\n", "\r\n") : RetiredChart);
                File.Copy(Path.Combine(Application.dataPath, "Audio", "PlaceholderBeat.wav"), music);
                switch (state)
                {
                    case "only the music": File.Delete(chart); break;
                    case "edited chart": File.WriteAllText(chart, RetiredChart.Replace("0.25", "0.26")); break;
                    case "other music": File.WriteAllText(music, "my music"); break;
                    case "extra file": File.WriteAllText(Path.Combine(demo, "notes.txt"), "mine"); break;
                    case "extra folder": Directory.CreateDirectory(Path.Combine(demo, "backup")); break;
                }

                int before = Directory.GetFileSystemEntries(demo).Length;
                ContentBootstrapper.RemoveRetiredSong(dest);

                Assert.That(Directory.Exists(demo), Is.EqualTo(!removed));
                if (!removed)
                    Assert.That(Directory.GetFileSystemEntries(demo).Length, Is.EqualTo(before), "All files must stay.");
                Assert.That(File.Exists(otherSong), Is.True);
                Assert.DoesNotThrow(() => ContentBootstrapper.RemoveRetiredSong(dest), "The next start is safe.");
            }
            finally
            {
                if (Directory.Exists(dest))
                    Directory.Delete(dest, recursive: true);
            }
        }

        /// <summary>The verse repeats after 8 measures, and the chorus after 12. Each phrase ends with a rest.</summary>
        [Test]
        public void LanternWaltzRepeatsItsPhrases()
        {
            const int measure = 3 * Constants.Ppq;
            Chart chart = Load("lantern-waltz");
            string[] Phrase(int start) => chart.Notes
                .Where(n => n.Tick >= start * measure && n.Tick < (start + 6) * measure)
                .Select(n => $"{n.Tick - start * measure} {n.Type} {n.X} {n.Zone} {n.DurationTicks}").ToArray();

            Assert.That(Phrase(2), Is.Not.Empty.And.EqualTo(Phrase(10)));
            Assert.That(Phrase(26), Is.Not.Empty.And.EqualTo(Phrase(38)));
            Assert.That(chart.Notes.Any(n => n.IsRival), Is.False);
            Assert.That(chart.Notes.Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
            foreach (int last in new[] { 9, 17, 25, 33 })
                Assert.That(chart.Notes.Count(n => n.Tick / measure == last), Is.EqualTo(1), $"measure {last}");
        }

        /// <summary>A phrase that repeats must have the same rhythm and the same positions, or mirrored positions.</summary>
        [TestCase(2, 6, 3, false)]
        [TestCase(10, 14, 3, true)]
        [TestCase(22, 26, 4, false)]
        public void SignalDriftPhrasesRepeat(int first, int second, int measures, bool mirrored)
        {
            const int measure = 4 * Constants.Ppq;
            Note[] Phrase(int start) => Load("signal-drift").Notes
                .Where(n => !n.IsRival && n.Tick >= start * measure && n.Tick < (start + measures) * measure)
                .OrderBy(n => n.Tick).ThenBy(n => n.X).ToArray();

            Note[] a = Phrase(first);
            Note[] b = Phrase(second);
            Assert.That(b.Length, Is.EqualTo(a.Length));
            for (int i = 0; i < a.Length; i++)
            {
                Assert.That(b[i].Tick - second * measure, Is.EqualTo(a[i].Tick - first * measure));
                Assert.That(b[i].Type, Is.EqualTo(a[i].Type));
                if (a[i].Type == NoteType.Top)
                    Assert.That(b[i].Zone, Is.EqualTo(mirrored ? 2 - a[i].Zone : a[i].Zone));
                else
                    Assert.That(b[i].X, Is.EqualTo(mirrored ? 1.0 - a[i].X : a[i].X).Within(1e-6));
            }
        }

        /// <summary>The start of the chorus repeats, and the second rise is the mirror of the first.</summary>
        [Test]
        public void NightRelayRepeatsItsPhrases()
        {
            const int measure = 4 * Constants.Ppq;
            Chart chart = Load("night-relay");
            Note[] Phrase(int start) => chart.Notes
                .Where(n => !n.IsRival && n.Tick >= start * measure && n.Tick < (start + 4) * measure)
                .OrderBy(n => n.Tick).ThenBy(n => n.X).ToArray();
            string[] Keys(int start) => Phrase(start)
                .Select(n => $"{n.Tick - start * measure} {n.Type} {n.X} {n.Zone} {n.IsGold}").ToArray();

            Assert.That(Keys(18), Is.Not.Empty.And.EqualTo(Keys(34)));

            Note[] rise = Phrase(14);
            Note[] mirror = Phrase(30);
            Assert.That(mirror.Length, Is.EqualTo(rise.Length).And.GreaterThan(0));
            for (int i = 0; i < rise.Length; i++)
            {
                Assert.That(mirror[i].Tick - 30 * measure, Is.EqualTo(rise[i].Tick - 14 * measure));
                if (rise[i].Type == NoteType.Top)
                    Assert.That(mirror[i].Zone, Is.EqualTo(2 - rise[i].Zone));
                else
                    Assert.That(mirror[i].X, Is.EqualTo(1.0 - rise[i].X).Within(1e-6));
            }
        }

        /// <summary>The hard chart starts easy, has a rest before the last part, and has one short peak at the end.</summary>
        [Test]
        public void HardNightRelayHasARestAndAShortPeak()
        {
            const int measure = 4 * Constants.Ppq;
            Note[] player = Load("night-relay-hard").Notes.Where(n => !n.IsRival).ToArray();
            double Rate(int start, int measures) => player.Count(n => n.Tick >= start * measure && n.Tick < (start + measures) * measure)
                / (measures * 4 * 60.0 / 170.0);

            double intro = Rate(2, 4), chorus = Rate(18, 8), rest = Rate(26, 4), peak = Rate(38, 4);
            Assert.That(intro, Is.LessThan(2.0));
            Assert.That(rest, Is.LessThan(0.5 * chorus));
            Assert.That(peak, Is.GreaterThan(chorus).And.LessThan(5.5));
            for (int start = 2; start < 38; start += 4)
                Assert.That(Rate(start, 4), Is.LessThan(peak), $"measure {start}");
        }

        /// <summary>The song teaches hard charts: each part adds one thing, and the peak is at the end.</summary>
        [Test]
        public void MorningKitesTeachesOneThingAtATime()
        {
            const int measure = 4 * Constants.Ppq;
            Note[] notes = Load("morning-kites-hard").Notes.ToArray();
            Note[] Part(int start, int measures) => notes.Where(n => n.Tick >= start * measure && n.Tick < (start + measures) * measure).ToArray();
            double Rate(int start, int measures) => Part(start, measures).Length / (measures * 4 * 60.0 / 138.0);
            int Pairs(int start, int measures) => Part(start, measures).GroupBy(n => n.Tick).Count(g => g.Count() == 2);

            Assert.That(notes.Any(n => n.IsRival), Is.False);
            Assert.That(notes.Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));

            // The intro has only the melody. The verse adds the beat, and then two notes together.
            Assert.That(Part(2, 4).Select(n => n.Type), Is.All.EqualTo(NoteType.Tap));
            Assert.That(Part(6, 4).Any(n => n.Type == NoteType.Vertical), Is.True);
            Assert.That(Pairs(2, 8), Is.Zero);
            Assert.That(Pairs(10, 4), Is.GreaterThan(0));

            double chorus = Rate(14, 8), rest = Rate(22, 4), peak = Rate(32, 4);
            Assert.That(Rate(2, 4), Is.LessThan(2.0));
            Assert.That(rest, Is.LessThanOrEqualTo(0.5 * chorus));
            Assert.That(peak, Is.GreaterThan(chorus).And.LessThan(4.5));
            for (int start = 2; start < 32; start += 2)
                Assert.That(Rate(start, 2), Is.LessThan(peak), $"measure {start}");
        }

        /// <summary>The medium chart gets ready for the hard chart: two notes together are only in the last chorus.</summary>
        [Test]
        public void MediumMorningKitesKeepsTheHardPartsForTheEnd()
        {
            const int lastChorus = 28 * 4 * Constants.Ppq;
            Note[] notes = Load("morning-kites").Notes.OrderBy(n => n.Tick).ToArray();
            Note[] before = notes.Where(n => n.Tick < lastChorus).ToArray();

            Assert.That(notes.Any(n => n.IsRival), Is.False);
            Assert.That(notes.Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
            Assert.That(notes.GroupBy(n => n.Tick).Count(g => g.Count() == 2), Is.EqualTo(3));
            for (int i = 1; i < before.Length; i++)
                Assert.That(before[i].Tick - before[i - 1].Tick, Is.GreaterThanOrEqualTo(Constants.Ppq), $"tick {before[i].Tick}");
        }

        /// <summary>The easy chart has one note at a time, and all the note types.</summary>
        [Test]
        public void EasyMorningKitesHasOneNoteAtATime()
        {
            Note[] notes = Load("morning-kites-easy").Notes.OrderBy(n => n.Tick).ToArray();

            Assert.That(notes.Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
            for (int i = 1; i < notes.Length; i++)
            {
                Assert.That(notes[i].Tick - notes[i - 1].Tick, Is.GreaterThanOrEqualTo(Constants.Ppq), $"tick {notes[i].Tick}");
                Assert.That(notes[i].Tick, Is.GreaterThan(notes[i - 1].EndTick), $"tick {notes[i].Tick}");
            }
        }

        /// <summary>The rival answers in the rests, so no rival note is at the same time as a player note.</summary>
        [Test]
        public void NightRelayTakesTurns()
        {
            Chart chart = Load("night-relay");
            int[] player = chart.Notes.Where(n => !n.IsRival).Select(n => n.Tick).ToArray();
            int[] rival = chart.Notes.Where(n => n.IsRival).Select(n => n.Tick).ToArray();
            Assert.That(rival, Is.Not.Empty);
            Assert.That(rival.Intersect(player), Is.Empty);
            Assert.That(chart.Notes.Where(n => !n.IsRival).Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
        }

        /// <summary>Undoes each change to a bundled chart, newest first.</summary>
        private static IEnumerable<string> OldVersions(string name, string json)
        {
            if (name == "tutorial")
            {
                yield return json.Replace(", \"gold\": true", string.Empty);
                yield break;
            }

            yield return json.Replace(SharedMusic, name + ".wav").Replace(SharedWaltz, name + ".wav");
            if (name != "signal-drift")
                yield break;

            json = File.ReadAllText(OldSignalDrift).Replace("\r\n", "\n");
            yield return json;

            // The six rival top notes were taps at these positions.
            var positions = new Queue<string>(new[] { "0.5", "0.62", "0.62", "0.38", "0.5", "0.74" });
            json = Regex.Replace(json, "\"type\": \"top\", \"zone\": \\d, \"rival\"",
                match => $"\"type\": \"tap\", \"x\": {positions.Dequeue()}, \"rival\"");
            yield return json;

            yield return Regex.Replace(json, "(\"tick\": (?!17280,|56160,)\\d+, \"type\": \"tap\", \"x\": [\\d.]+), \"gold\": true", "$1")
                .Replace("\"rivalHp\": 540", "\"rivalHp\": 480");
        }

        [Test]
        public void RivalTopNotesDoNotStartWhileThePlayerUsesTheCircles()
        {
            Note[] tops = Load("signal-drift").Notes.Where(n => n.Type == NoteType.Top).ToArray();
            Note[] rival = tops.Where(n => n.IsRival).ToArray();
            Assert.That(rival, Is.Not.Empty);

            foreach (double approach in Constants.ApproachTimeOptions)
            foreach (Note note in rival)
            foreach (Note player in tops.Where(n => !n.IsRival && n.Zone == note.Zone))
            {
                double gap = System.Math.Abs(note.TimeSec - approach - player.TimeSec);
                Assert.That(gap, Is.GreaterThan(0.2), $"approach {approach}, tick {note.Tick}");
            }
        }

        [TestCase("tutorial")]
        [TestCase("lantern-waltz")]
        [TestCase("lantern-waltz-easy")]
        [TestCase("lantern-waltz-hard")]
        [TestCase("signal-drift")]
        [TestCase("signal-drift-easy")]
        [TestCase("signal-drift-hard")]
        [TestCase("night-relay")]
        [TestCase("night-relay-easy")]
        [TestCase("morning-kites-easy")]
        [TestCase("morning-kites")]
        [TestCase("morning-kites-hard")]
        public void PlayerNotesAreNotAmbiguous(string name)
        {
            Note[] notes = Load(name).Notes.Where(n => !n.IsRival).OrderBy(n => n.TimeSec).ToArray();
            for (int i = 1; i < notes.Length; i++)
            {
                double gap = notes[i].TimeSec - notes[i - 1].TimeSec;
                if (gap < 1e-9)
                    Assert.That(System.Math.Abs(notes[i].X - notes[i - 1].X), Is.GreaterThan(2 * Constants.TapHitHalfWidth));
                else
                    Assert.That(gap, Is.GreaterThanOrEqualTo(2 * Constants.GoodWindow), $"tick {notes[i].Tick}");
            }
        }

        private static string Key(Note n) => $"{n.Tick} {n.Type} {n.X} {n.Zone} {n.DurationTicks} {n.IsGold} {n.IsRival}";

        /// <summary>Each version has the same music and rival, and all the notes of the easier version.</summary>
        [TestCase("signal-drift-easy", "signal-drift")]
        [TestCase("signal-drift", "signal-drift-hard")]
        [TestCase("lantern-waltz-easy", "lantern-waltz")]
        [TestCase("lantern-waltz", "lantern-waltz-hard")]
        [TestCase("night-relay-easy", "night-relay")]
        [TestCase("night-relay", "night-relay-hard")]
        [TestCase("morning-kites-easy", "morning-kites")]
        [TestCase("morning-kites", "morning-kites-hard")]
        public void AHarderVersionOnlyAddsPlayerNotes(string easier, string harder)
        {
            Chart few = Load(easier);
            Chart many = Load(harder);
            Assert.That(few.Notes.Select(Key), Is.SubsetOf(many.Notes.Select(Key)));
            Assert.That(few.Notes.Count(n => n.IsRival), Is.EqualTo(many.Notes.Count(n => n.IsRival)));
            Assert.That(few.Meta.Level, Is.LessThan(many.Meta.Level));
            Assert.That(few.Meta.AudioFile, Is.EqualTo(many.Meta.AudioFile));
        }

        /// <summary>The hard chart of these songs adds only the beat for the other hand.</summary>
        [TestCase("signal-drift")]
        [TestCase("lantern-waltz")]
        [TestCase("night-relay")]
        public void AHardVersionAddsOnlyTheBeat(string name)
        {
            string[] full = Load(name).Notes.Select(Key).ToArray();
            Note[] player = Load(name + "-hard").Notes.Where(n => !n.IsRival).ToArray();
            foreach (Note added in player.Where(n => !full.Contains(Key(n))))
            {
                Assert.That(added.Type, Is.EqualTo(NoteType.Vertical));
                Assert.That(added.Tick % Constants.Ppq, Is.Zero, "An added note must be on a beat.");
            }
        }

        /// <summary>A chart with a beat for the other hand must be possible with two hands.</summary>
        [TestCase("signal-drift-hard")]
        [TestCase("lantern-waltz-hard")]
        [TestCase("night-relay-hard")]
        [TestCase("morning-kites")]
        [TestCase("morning-kites-hard")]
        public void AChartWithABeatNeedsTwoHandsAtMost(string name)
        {
            Note[] player = Load(name).Notes.Where(n => !n.IsRival).ToArray();
            bool addsANoteInAHold = false;
            foreach (Note note in player)
            {
                Note[] held = player.Where(n => n.Type == NoteType.Long && n.Tick < note.Tick && n.EndTick > note.Tick).ToArray();
                Assert.That(held.Length + player.Count(n => n.Tick == note.Tick), Is.LessThanOrEqualTo(2), $"tick {note.Tick}");
                foreach (Note hold in held)
                {
                    addsANoteInAHold = true;
                    Assert.That(System.Math.Abs(note.X - hold.X), Is.GreaterThan(2 * Constants.TapHitHalfWidth), $"tick {note.Tick}");
                }
            }

            Assert.That(addsANoteInAHold, Is.True);
        }

        [TestCase("signal-drift")]
        [TestCase("night-relay")]
        public void AnEasyDuelHasOneBeatBetweenNotes(string name)
        {
            Chart full = Load(name);
            Chart easy = Load(name + "-easy");
            Note[] player = easy.Notes.Where(n => !n.IsRival).OrderBy(n => n.Tick).ToArray();
            Assert.That(player.Select(n => n.Type).Distinct(), Is.EquivalentTo(AllTypes));
            Assert.That(player.Length, Is.LessThan(0.6 * full.Notes.Count(n => !n.IsRival)));
            for (int i = 1; i < player.Length; i++)
                Assert.That(player[i].Tick - player[i - 1].Tick, Is.GreaterThanOrEqualTo(Constants.Ppq), "One beat between notes.");
        }

        [TestCase("signal-drift", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("signal-drift", Judgment.Great, true, DuelOutcome.Win)]
        [TestCase("signal-drift", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("signal-drift", Judgment.Miss, true, DuelOutcome.Lose)]
        [TestCase("signal-drift-hard", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("signal-drift-hard", Judgment.Great, true, DuelOutcome.Win)]
        [TestCase("signal-drift-hard", Judgment.Good, true, DuelOutcome.Lose)]
        [TestCase("signal-drift-hard", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("signal-drift-hard", Judgment.Miss, true, DuelOutcome.Lose)]
        [TestCase("signal-drift-easy", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("signal-drift-easy", Judgment.Good, true, DuelOutcome.Win)]
        [TestCase("signal-drift-easy", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("signal-drift-easy", Judgment.Miss, true, DuelOutcome.Lose)]
        [TestCase("night-relay", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("night-relay", Judgment.Great, true, DuelOutcome.Win)]
        [TestCase("night-relay", Judgment.Good, true, DuelOutcome.Lose)]
        [TestCase("night-relay", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("night-relay", Judgment.Miss, true, DuelOutcome.Lose)]
        [TestCase("night-relay-easy", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("night-relay-easy", Judgment.Good, true, DuelOutcome.Win)]
        [TestCase("night-relay-easy", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("night-relay-easy", Judgment.Miss, true, DuelOutcome.Lose)]
        [TestCase("night-relay-hard", Judgment.Just, true, DuelOutcome.Win)]
        [TestCase("night-relay-hard", Judgment.Great, true, DuelOutcome.Win)]
        [TestCase("night-relay-hard", Judgment.Good, true, DuelOutcome.Lose)]
        [TestCase("night-relay-hard", Judgment.Great, false, DuelOutcome.Lose)]
        [TestCase("night-relay-hard", Judgment.Miss, true, DuelOutcome.Lose)]
        public void DuelIsBalanced(string name, Judgment grade, bool useReflect, DuelOutcome expected)
        {
            Chart chart = Load(name);
            var duel = new DuelState(chart.Rival);
            Note[] notes = chart.Notes.OrderBy(n => n.TimeSec).ToArray();
            double finish = notes.Last().TimeSec;

            foreach (Note note in notes)
            {
                if (note.IsRival)
                    duel.OnCpuJudgment(note, CpuRival.ComputeGrade(note.Tick, chart.Rival.Accuracy));
                else
                    duel.OnPlayerJudgment(note, grade);

                if (useReflect)
                    duel.ActivateJustReflect();

                if (duel.IsFinished)
                {
                    finish = note.TimeSec;
                    break;
                }
            }

            Assert.That(duel.ResolveOutcome(), Is.EqualTo(expected), $"HP {duel.PlayerHp} / {duel.RivalHp}");
            if (grade != Judgment.Miss)
                Assert.That(finish, Is.GreaterThan(0.9 * notes.Last().TimeSec), "The duel must last for the song.");
            TestContext.WriteLine($"{grade} reflect={useReflect}: HP {duel.PlayerHp} / {duel.RivalHp}, end {finish:F1} s");
        }

        /// <summary>Reads the length of a PCM WAV file from its header.</summary>
        private static double WavSeconds(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int byteRate = System.BitConverter.ToInt32(bytes, 28);
            return (bytes.Length - 44) / (double)byteRate;
        }
    }
}

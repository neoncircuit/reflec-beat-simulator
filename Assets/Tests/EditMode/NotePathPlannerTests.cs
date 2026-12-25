using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks that the notes of a song move like pucks in air hockey, and that the paths are easy to read.</summary>
    public class NotePathPlannerTests
    {
        private const double Approach = 1.0;

        private static IEnumerable<string> BundledCharts() =>
            Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "charts"), "*.rbchart.json", SearchOption.AllDirectories)
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name);

        private static List<Note> Load(string fileName)
        {
            string path = Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "charts"), fileName, SearchOption.AllDirectories).Single();
            Chart chart = ChartParser.Parse(File.ReadAllText(path));
            new TimingConverter(chart.Timing).ApplyTimes(chart.Notes);
            return chart.Notes;
        }

        private static Note Tap(double timeSec, float x, bool rival = false, string type = NoteType.Tap) =>
            new Note { Type = type, X = x, TimeSec = timeSec, Tick = (int)(timeSec * 960), IsRival = rival };

        [TestCaseSource(nameof(BundledCharts))]
        public void EachNoteGetsToItsTarget(string chart)
        {
            List<Note> notes = Load(chart);
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(notes, Approach);
            Assert.That(paths.Count, Is.EqualTo(notes.Count));
            foreach (Note note in notes)
            {
                NotePath path = paths[note];
                Assert.That(path.EndX, Is.EqualTo(NotePathPlanner.TargetX(note)).Within(1e-6f), $"Tick {note.Tick}");
                for (float progress = 0f; progress <= 1f; progress += 0.01f)
                    Assert.That(path.At(progress), Is.InRange(0.03f, 0.97f), $"Tick {note.Tick}");
            }
        }

        [TestCaseSource(nameof(BundledCharts))]
        public void TapsComeAtAnAngleAndSomeBounce(string chart)
        {
            List<Note> notes = Load(chart);
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(notes, Approach);
            Note[] taps = notes.Where(n => n.Type == NoteType.Tap && !n.IsRival && !n.IsGold).ToArray();
            int bounces = taps.Count(n => paths[n].WallHits > 0);
            int straight = taps.Count(n => paths[n].Length < 0.09f);
            Debug.Log($"PATHS {chart}: {taps.Length} taps, {bounces} bounce, {straight} are straight");

            Assert.That(straight, Is.LessThanOrEqualTo(taps.Length / 10));
            Assert.That(bounces, Is.InRange(taps.Length / 10, taps.Length / 2));
            foreach (Note note in notes.Where(n => n.Type == NoteType.Vertical || n.Type == NoteType.BigBang))
                Assert.That(paths[note].Length, Is.Zero, $"Tick {note.Tick}");
            foreach (Note note in notes.Where(n => n.Type == NoteType.Long || n.Type == NoteType.Top))
                Assert.That(paths[note].WallHits, Is.Zero, $"Tick {note.Tick}");
        }

        /// <summary>The player needs time to see where a note goes after the last wall.</summary>
        [TestCaseSource(nameof(BundledCharts))]
        public void TheLastWallIsNotTooLate(string chart)
        {
            foreach (KeyValuePair<Note, NotePath> pair in NotePathPlanner.Plan(Load(chart), Approach).Where(p => p.Value.WallHits > 0))
            {
                float latest = pair.Key.IsGold ? 0.75f : NotePathPlanner.LatestWall;
                Assert.That(pair.Value.WallHitsAt(latest + 0.001f), Is.EqualTo(pair.Value.WallHits), $"Tick {pair.Key.Tick}");
            }
        }

        [TestCaseSource(nameof(BundledCharts))]
        public void NotesThatArriveTogetherDoNotCross(string chart)
        {
            List<Note> notes = Load(chart);
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(notes, Approach);
            // Gold notes go across the playfield, and circle notes are on the other layer.
            var together = notes.Where(n => !n.IsRival && !n.IsGold && n.Type != NoteType.Top && n.Type != NoteType.BigBang).GroupBy(n => n.Tick);
            foreach (Note[] pair in together.Select(g => g.OrderBy(n => n.X).ToArray()).Where(g => g.Length == 2))
                for (float progress = 0f; progress <= 1f; progress += 0.05f)
                    Assert.That(paths[pair[1]].At(progress) - paths[pair[0]].At(progress), Is.GreaterThan(0.1f), $"Tick {pair[0].Tick}");
        }

        [TestCaseSource(nameof(BundledCharts))]
        public void SomeLongNotesAreSteep(string chart)
        {
            List<Note> notes = Load(chart);
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(notes, Approach);
            Note[] longs = notes.Where(n => n.Type == NoteType.Long && !n.IsRival).ToArray();
            int steep = longs.Count(n => paths[n].Length >= NotePathPlanner.MinSteepLong - 0.001f);
            Debug.Log($"LONGS {chart}: {longs.Length} long notes, {steep} are steep");
            Assert.That(steep, Is.InRange(1, (longs.Length + 1) / 2));
        }

        [Test]
        public void ALongNoteIsNotSteepIfItsBarIsAcrossACircleThatThePlayerMustHit([Values(0, 1, 2)] int zone)
        {
            var first = new Note { Type = NoteType.Long, X = 0.62f, TimeSec = 10.0, EndTimeSec = 11.5, Tick = 9600 };
            var second = new Note { Type = NoteType.Long, X = 0.62f, TimeSec = 14.0, EndTimeSec = 15.0, Tick = 13440 };
            var circle = new Note { Type = NoteType.Top, Zone = zone, TimeSec = 10.6, Tick = 10176 };
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(new[] { first, circle, second }, Approach);
            // The steep bar goes across the center circle only.
            bool firstIsSteep = zone != 1;
            Assert.That(paths[first].Length >= NotePathPlanner.MinSteepLong - 0.001f, Is.EqualTo(firstIsSteep));
            Assert.That(paths[second].Length >= NotePathPlanner.MinSteepLong - 0.001f, Is.EqualTo(!firstIsSteep));
        }

        [Test]
        public void TheWallProgressAgreesWithThePath([Values(1, 2, 3)] int walls, [Values(false, true)] bool right)
        {
            var path = new NotePath(0.3f, 0.6f, walls, right);
            for (int i = 0; i < walls; i++)
            {
                float wall = path.IsRightWall(i) ? 1f - NotePath.WallMargin : NotePath.WallMargin;
                Assert.That(path.At(path.WallProgress(i)), Is.EqualTo(wall).Within(1e-4f));
                Assert.That(path.WallHitsAt(path.WallProgress(i) + 0.001f), Is.EqualTo(i + 1));
            }
        }

        [Test]
        public void ARivalNoteLeavesFromWhereThePlayerHitTheLastNote()
        {
            Note hit = Tap(10.0, 0.7f);
            Note rival = Tap(11.2, 0.3f, rival: true);
            NotePath path = NotePathPlanner.Plan(new[] { hit, rival }, Approach)[rival];
            Assert.That(path, Is.EqualTo(new NotePath(0.7f, 0.3f)));
        }

        [Test]
        public void ANoteComesFromWhereTheRivalHitTheLastNote([Values(0.2f, 0.8f)] float rivalX)
        {
            Note rival = Tap(10.0, rivalX, rival: true);
            // A note directly after it, so that this one does not bounce.
            Note note = Tap(11.2, 0.5f);
            Note next = Tap(11.4, 0.5f);
            NotePath path = NotePathPlanner.Plan(new[] { rival, note, next }, Approach)[note];
            Assert.That(path.StartX, Is.EqualTo(rivalX).Within(1e-4f));
            Assert.That(path.WallHits, Is.Zero);
        }

        [Test]
        public void ATapAtAnyPositionHasAPathThatIsEasyToRead([Values(false, true)] bool withNextNote)
        {
            for (int x = 0; x <= 100; x += 2)
            for (int beat = 0; beat < 40; beat += 4)
            {
                Note note = Tap(10.0 + beat, x / 100f);
                var notes = new List<Note> { note };
                if (withNextNote)
                    notes.Add(Tap(note.TimeSec + 0.2, 0.5f));

                NotePath path = NotePathPlanner.Plan(notes, Approach)[note];
                Assert.That(path.WallHits, Is.EqualTo(withNextNote ? 0 : 1));
                Assert.That(path.Length, Is.InRange(0.1f, 1.3f), $"x {note.X}, start {path.StartX}");
                Assert.That(path.StartX, Is.InRange(0.03f, 0.97f), $"x {note.X}");
                Assert.That(path.At(1f), Is.EqualTo(note.X).Within(1e-6f));
            }
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.EditorTools;
using UnityEngine;

namespace ReflecBeatSimulator.Tests.EditMode
{
    /// <summary>Tests the check for places that a player possibly cannot play.</summary>
    public class ChartCheckTests
    {
        /// <summary>One beat is 480 ticks and 0.5 seconds.</summary>
        private static Chart MakeChart(string notes, string rival = "")
        {
            return ChartParser.Parse("{ \"version\": 1, \"meta\": { \"title\": \"T\", \"artist\": \"A\", \"charter\": \"C\", \"audioFile\": \"a.wav\", " +
                "\"difficulty\": \"EASY\", \"level\": 1 }, \"timing\": { \"ppq\": 480, \"audioOffsetMs\": 0, " +
                $"\"bpmChanges\": [{{ \"tick\": 0, \"bpm\": 120 }}] }}, {rival} \"notes\": [{notes}] }}");
        }

        private static string Tap(int tick, string x) => $"{{ \"tick\": {tick}, \"type\": \"tap\", \"x\": {x} }}";

        private static string Top(int tick, int zone) => $"{{ \"tick\": {tick}, \"type\": \"top\", \"zone\": {zone} }}";

        private static string Hold(int tick, string x, int length) =>
            $"{{ \"tick\": {tick}, \"type\": \"long\", \"x\": {x}, \"durationTicks\": {length} }}";

        private static string BigBang(int tick) => $"{{ \"tick\": {tick}, \"type\": \"bigbang\" }}";

        private static string Join(params string[] notes) => string.Join(",", notes);

        private static void AssertOneProblem(Chart chart, int tick, string message)
        {
            List<ChartProblem> problems = ChartCheck.FindProblems(chart);
            Assert.That(problems.Select(p => $"{p.Tick}: {p.Message}").ToArray(), Has.Length.EqualTo(1));
            Assert.That(problems[0].Tick, Is.EqualTo(tick));
            Assert.That(problems[0].Message, Does.Contain(message));
        }

        private static void AssertNoProblem(Chart chart)
        {
            Assert.That(ChartCheck.FindProblems(chart).Select(p => $"{p.Tick}: {p.Message}"), Is.Empty);
        }

        [TestCase("tutorial")]
        [TestCase("lantern-waltz")]
        [TestCase("lantern-waltz-easy")]
        [TestCase("lantern-waltz-hard")]
        [TestCase("signal-drift-easy")]
        [TestCase("signal-drift")]
        [TestCase("signal-drift-hard")]
        public void BundledChartsHaveNoProblems(string name)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "charts", name, name + ".rbchart.json");
            AssertNoProblem(ChartParser.Parse(File.ReadAllText(path)));
        }

        [Test]
        public void AnEmptyChartHasNoProblems()
        {
            AssertNoProblem(MakeChart(string.Empty));
        }

        [TestCase(960, true)]
        [TestCase(1040, true)] // Triplet
        [TestCase(1020, true)] // Thirty-second note
        [TestCase(961, false)]
        [TestCase(1000, true)]
        [TestCase(1230, false)]
        public void FindsTicksThatAreNotOnTheGrid(int tick, bool isOnGrid)
        {
            Chart chart = MakeChart(Tap(tick, "0.5"));
            if (isOnGrid)
                AssertNoProblem(chart);
            else
                AssertOneProblem(chart, tick, "grid");
        }

        [TestCase("0.1", true)]
        [TestCase("0.9", true)]
        [TestCase("0.09", false)]
        [TestCase("0.95", false)]
        public void FindsNotesNearTheSide(string x, bool isGood)
        {
            Chart chart = MakeChart(Tap(480, x));
            if (isGood)
                AssertNoProblem(chart);
            else
                AssertOneProblem(chart, 480, "side");
        }

        [Test]
        public void FindsNotesThatShareATouch()
        {
            AssertOneProblem(MakeChart(Join(Tap(480, "0.5"), Tap(480, "0.6"))), 480, "same time");
            AssertOneProblem(MakeChart(Join(Tap(480, "0.5"), Tap(600, "0.5"))), 600, "125 ms");
            AssertOneProblem(MakeChart(Join(Top(480, 1), Top(600, 1))), 600, "125 ms");
            AssertOneProblem(MakeChart(Join(Tap(480, "0.5"), BigBang(480))), 480, "same time");
        }

        [Test]
        public void AllowsNotesThatDoNotShareATouch()
        {
            // The touch regions of these two notes only meet at their sides.
            AssertNoProblem(MakeChart(Join(Tap(480, "0.5"), Tap(480, "0.65"))));
            AssertNoProblem(MakeChart(Join(Tap(480, "0.4"), Tap(600, "0.6"))));
            AssertNoProblem(MakeChart(Join(Tap(480, "0.5"), Tap(720, "0.5"))));
            // One is on the line and one is in a circle.
            AssertNoProblem(MakeChart(Join(Tap(480, "0.5"), Top(480, 1))));
        }

        [Test]
        public void FindsANoteBelowTheFingerThatHolds()
        {
            AssertOneProblem(MakeChart(Join(Hold(480, "0.5", 1920), Tap(1440, "0.55"))), 1440, "holds a long note");
            AssertNoProblem(MakeChart(Join(Hold(480, "0.5", 1920), Tap(1440, "0.8"))));
            AssertNoProblem(MakeChart(Join(Hold(480, "0.5", 1920), BigBang(1440))));
        }

        [Test]
        public void FindsMoreThanTwoFingers()
        {
            AssertOneProblem(MakeChart(Join(Tap(480, "0.2"), Tap(480, "0.5"), Tap(480, "0.8"))), 480, "3 fingers");
            AssertOneProblem(MakeChart(Join(Hold(480, "0.2", 1920), Tap(960, "0.5"), Tap(960, "0.8"))), 960, "3 fingers");
        }

        [Test]
        public void ReleaseAndNextNoteCanBeAtTheSameTick()
        {
            AssertNoProblem(MakeChart(Join(Hold(480, "0.3", 480), Hold(480, "0.7", 480), Tap(960, "0.3"), Tap(960, "0.7"))));
        }

        [Test]
        public void FindsAStepThatNoHandCanMake()
        {
            // The right hand holds at the right side, so the left hand must go all the way in 125 ms.
            AssertOneProblem(MakeChart(Join(Hold(480, "0.9", 1920), Tap(960, "0.1"), Tap(1080, "0.7"))), 1080, "No hand");
            // With no hold, the other hand is free.
            AssertNoProblem(MakeChart(Join(Tap(960, "0.1"), Tap(1080, "0.7"))));
        }

        /// <summary>The first choice of hands is not always the good one, so the check must try each choice.</summary>
        [Test]
        public void TriesEachChoiceOfHands()
        {
            // The left hand must take 0.4, because the right hand then holds at 0.5.
            AssertNoProblem(MakeChart(Join(Tap(480, "0.4"), Hold(600, "0.6", 1920), Tap(720, "0.2"), Tap(840, "0.4"))));
            // The hands cannot cross: the note is on the other side of both holds.
            AssertOneProblem(MakeChart(Join(Hold(480, "0.4", 960), Hold(480, "0.7", 960), Tap(960, "0.9"))), 960, "3 fingers");
        }

        [Test]
        public void FindsARivalNoteThatStartsInABusyCircle()
        {
            const string rival = "\"rival\": { \"accuracy\": 0.95, \"rivalHp\": 10, \"playerHp\": 100 },";
            // The rival note starts 1.0 s before its time, at tick 960.
            string busy = Join(Top(960, 1), "{ \"tick\": 1920, \"type\": \"top\", \"zone\": 1, \"rival\": true }");
            string free = Join(Top(960, 0), "{ \"tick\": 1920, \"type\": \"top\", \"zone\": 1, \"rival\": true }");

            AssertOneProblem(MakeChart(busy, rival), 1920, "circle");
            AssertNoProblem(MakeChart(free, rival));
        }

        [Test]
        public void FindsADuelThatThePlayerCannotWin()
        {
            string rivalNotes = string.Join(",", Enumerable.Range(1, 14).Select(i => $"{{ \"tick\": {i * 480}, \"type\": \"tap\", \"x\": 0.5, \"rival\": true }}"));

            // 13 hits of 8 HP are more than 100 HP.
            AssertOneProblem(MakeChart(rivalNotes), 13 * 480, "Make playerHp larger");
            AssertOneProblem(MakeChart(rivalNotes, "\"rival\": { \"accuracy\": 0.95, \"rivalHp\": 100, \"playerHp\": 150 },"), 14 * 480, "cannot win");
            AssertNoProblem(MakeChart(rivalNotes, "\"rival\": { \"accuracy\": 0.95, \"rivalHp\": 100, \"playerHp\": 300 },"));
        }

        [Test]
        public void FindsADuelThatEndsTooSoon()
        {
            string notes = string.Join(",", Enumerable.Range(1, 40).Select(i => Tap(i * 480, "0.5"))) +
                ", { \"tick\": 480, \"type\": \"vertical\", \"x\": 0.5, \"rival\": true }";

            // Seven JUST hits fill the gauge, and one reflect is 30 HP.
            AssertOneProblem(MakeChart(notes, "\"rival\": { \"accuracy\": 0.95, \"rivalHp\": 30, \"playerHp\": 100 },"), 7 * 480, "Make rivalHp larger");
            AssertNoProblem(MakeChart(notes, "\"rival\": { \"accuracy\": 0.95, \"rivalHp\": 151, \"playerHp\": 200 },"));
        }

        [Test]
        public void CountsTheNotes()
        {
            // One note each second for ten seconds, and then five notes in one second.
            IEnumerable<string> slow = Enumerable.Range(0, 10).Select(i => Tap(i * 960, "0.5"));
            IEnumerable<string> fast = Enumerable.Range(0, 5).Select(i => Tap(9600 + i * 240, i % 2 == 0 ? "0.3" : "0.7"));
            string rival = "{ \"tick\": 480, \"type\": \"tap\", \"x\": 0.5, \"rival\": true }";
            var stats = new ChartStats(MakeChart(string.Join(",", slow.Concat(fast)) + "," + rival));

            Assert.That(stats.PlayerNotes, Is.EqualTo(15));
            Assert.That(stats.RivalNotes, Is.EqualTo(1));
            Assert.That(stats.NotesPerSec, Is.EqualTo(15 / 11.0).Within(1e-9));
            // From 7.0 s (exclusive) to 11.0 s: 8 s, 9 s, and the five fast notes.
            Assert.That(stats.BusiestNotesPerSec, Is.EqualTo(7 / 4.0).Within(1e-9));
        }

        [Test]
        public void AnEmptyChartHasNoDensity()
        {
            var stats = new ChartStats(MakeChart(string.Empty));
            Assert.That(new[] { stats.PlayerNotes, stats.RivalNotes, stats.NotesPerSec, stats.BusiestNotesPerSec }, Is.All.Zero);
        }

        [Test]
        public void ReportGivesTheReasonForAChartThatCannotBeRead()
        {
            string directory = Path.Combine(Application.temporaryCachePath, "chart-report-test");
            try
            {
                Directory.CreateDirectory(directory);
                Assert.That(ChartReport.Read(directory).Error, Does.Contain("no *.rbchart.json"));

                string path = Path.Combine(directory, "a.rbchart.json");
                File.WriteAllText(path, "{ \"version\": 1 }");
                ChartReport broken = ChartReport.Read(directory);
                Assert.That(broken.Error, Does.Contain("meta"));
                Assert.That(broken.Label, Is.EqualTo("chart-report-test (cannot be read)"));

                ChartWriter.Write(MakeChart(Join(Tap(480, "0.5"), Tap(600, "0.5"))), path);
                ChartReport good = ChartReport.Read(directory);
                Assert.That(good.Error, Is.Null);
                Assert.That(good.Label, Is.EqualTo("T - A [EASY 1]"));
                Assert.That(good.Problems, Has.Count.EqualTo(1));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}

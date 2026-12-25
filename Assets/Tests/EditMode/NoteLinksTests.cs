using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks which notes have a line between them, and that the line follows the notes.</summary>
    public class NoteLinksTests
    {
        private static Note Tap(double timeSec, float x, bool gold = false, bool rival = false, string type = NoteType.Tap) =>
            new Note { Type = type, X = x, TimeSec = timeSec, Tick = (int)(timeSec * 960), IsGold = gold, IsRival = rival };

        private static IEnumerable<string> BundledCharts() =>
            Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "charts"), "*.rbchart.json", SearchOption.AllDirectories)
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name);

        [TestCase(0.45, 0.5f, true, TestName = "SameSpot")]
        [TestCase(0.55, 0.5f, false, TestName = "SameSpotButSlow")]
        [TestCase(0.25, 0.62f, true, TestName = "QuickStep")]
        [TestCase(0.45, 0.62f, false, TestName = "SlowStep")]
        [TestCase(0.25, 0.74f, false, TestName = "QuickButFar")]
        public void TheGapAndTheDistanceMakeTheLink(double gap, float x, bool linked)
        {
            Note first = Tap(10.0, 0.5f);
            Note next = Tap(10.0 + gap, x);
            Dictionary<Note, Note> links = NoteLinks.Find(new[] { next, first });
            Assert.That(links.Count, Is.EqualTo(linked ? 1 : 0));
            if (linked)
                Assert.That(links[first], Is.SameAs(next));
        }

        [Test]
        public void OnlyPlainPlayerTapsThatArriveAloneHaveLinks()
        {
            Assert.That(NoteLinks.Find(new[] { Tap(10.0, 0.5f), Tap(10.2, 0.5f, gold: true) }), Is.Empty);
            Assert.That(NoteLinks.Find(new[] { Tap(10.0, 0.5f), Tap(10.2, 0.5f, type: NoteType.Vertical) }), Is.Empty);
            Assert.That(NoteLinks.Find(new[] { Tap(10.0, 0.5f, rival: true), Tap(10.2, 0.5f, rival: true) }), Is.Empty);
            Assert.That(NoteLinks.Find(new[] { Tap(10.0, 0.5f), Tap(10.2, 0.5f), Tap(10.2, 0.8f) }), Is.Empty);
        }

        [TestCaseSource(nameof(BundledCharts))]
        public void LinkedNotesMoveInParallelAndDoNotBounce(string fileName)
        {
            string path = Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "charts"), fileName, SearchOption.AllDirectories).Single();
            Chart chart = ChartParser.Parse(File.ReadAllText(path));
            new TimingConverter(chart.Timing).ApplyTimes(chart.Notes);
            Dictionary<Note, Note> links = NoteLinks.Find(chart.Notes);
            Dictionary<Note, NotePath> paths = NotePathPlanner.Plan(chart.Notes, 1.0);
            Debug.Log($"LINKS {fileName}: {links.Count}");
            foreach (KeyValuePair<Note, Note> link in links)
            {
                NotePath first = paths[link.Key];
                NotePath next = paths[link.Value];
                Assert.That(first.WallHits + next.WallHits, Is.Zero, $"Tick {link.Key.Tick}");
                Assert.That(next.StartX - next.EndX, Is.EqualTo(first.StartX - first.EndX).Within(1e-4f), $"Tick {link.Key.Tick}");
            }
        }

        [Test]
        public void TheLineGoesFromTheNoteToTheNextNoteUntilTheHit()
        {
            PlayfieldRenderer playfield = new GameObject("Playfield").AddComponent<PlayfieldRenderer>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab");
            NoteObject first = Object.Instantiate(prefab).GetComponent<NoteObject>();
            NoteObject second = Object.Instantiate(prefab).GetComponent<NoteObject>();
            try
            {
                Note a = Tap(10.0, 0.5f);
                Note b = Tap(10.25, 0.62f);
                var pathB = new NotePath(0.42f, 0.62f);
                first.Initialize(a, playfield, 1.0, new NotePath(0.3f, 0.5f));
                first.SetLink(b, pathB);
                second.Initialize(b, playfield, 1.0, pathB);
                first.UpdatePosition(9.6);
                second.UpdatePosition(9.6);

                LineRenderer line = first.transform.Find("Link").GetComponent<LineRenderer>();
                Assert.That(line.enabled, Is.True);
                Assert.That(Vector3.Distance(line.GetPosition(0), first.transform.position), Is.LessThan(1e-3f));
                Assert.That(Vector3.Distance(line.GetPosition(1), second.transform.position), Is.LessThan(1e-3f));
                Assert.That(second.transform.Find("Link"), Is.Null);

                // The pool uses the object again for a note that has no link.
                first.ResetState();
                Assert.That(line.enabled, Is.False);
                first.Initialize(a, playfield, 1.0, new NotePath(0.3f, 0.5f));
                first.UpdatePosition(9.6);
                Assert.That(line.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
                Object.DestroyImmediate(playfield.gameObject);
            }
        }
    }
}

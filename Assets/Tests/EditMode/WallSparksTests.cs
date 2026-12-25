using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks the sparks at the places where a note hits a wall.</summary>
    public class WallSparksTests
    {
        private PlayfieldRenderer _playfield;
        private NoteObject _note;

        [SetUp]
        public void SetUp()
        {
            _playfield = new GameObject("Playfield").AddComponent<PlayfieldRenderer>();
            _note = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab")).GetComponent<NoteObject>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_note.gameObject);
            Object.DestroyImmediate(_playfield.gameObject);
        }

        private LineRenderer[] VisibleLines()
        {
            WallSparks sparks = _playfield.GetComponentInChildren<WallSparks>();
            return sparks == null ? new LineRenderer[0] : sparks.GetComponentsInChildren<LineRenderer>().Where(l => l.enabled).ToArray();
        }

        [Test]
        public void ANoteMakesASparkOnTheWallThatItHits([Values(false, true)] bool right)
        {
            var path = new NotePath(0.5f, 0.5f, 1, right);
            _note.Initialize(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 10.0 }, _playfield, 1.0, path);
            _note.UpdatePosition(9.45);
            Assert.That(VisibleLines(), Is.Empty);

            _note.UpdatePosition(9.55);
            LineRenderer wall = VisibleLines().Single(l => l.name == "Wall");
            Vector3 center = (wall.GetPosition(0) + wall.GetPosition(1)) / 2f;
            Assert.That(center.x, Is.EqualTo(_playfield.GetWorldPosition(right ? 1f : 0f).x).Within(1e-3f));
            Assert.That(center.y, Is.EqualTo(_note.GetPositionAt(0.5f).y).Within(1e-3f));

            // The rays stay in the playfield.
            foreach (LineRenderer ray in VisibleLines().Where(l => l.name == "Ray"))
                Assert.That((ray.GetPosition(1).x - center.x) * (right ? -1f : 1f), Is.GreaterThan(0f));

            _playfield.UpdateWallSparks(9.56 + WallSparks.DurationSec);
            Assert.That(VisibleLines(), Is.Empty);
        }

        [Test]
        public void ANoteThatDoesNotBounceMakesNoSpark()
        {
            _note.Initialize(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 10.0 }, _playfield, 1.0, new NotePath(0.1f, 0.5f));
            for (double time = 9.0; time <= 10.0; time += 0.05)
                _note.UpdatePosition(time);
            Assert.That(VisibleLines(), Is.Empty);
        }

        [Test]
        public void StopRemovesAllSparks()
        {
            _playfield.PlayWallSpark(1f, true, Color.white, 5.0, _note.TrailMaterial);
            Assert.That(VisibleLines(), Is.Not.Empty);
            _playfield.StopWallSparks();
            Assert.That(VisibleLines(), Is.Empty);
        }
    }
}

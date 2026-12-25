using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks the puck that goes to the rival when the player uses Just Reflect.</summary>
    public class ReflectShotTests
    {
        private const double Start = 5.0;
        private PlayfieldRenderer _playfield;
        private ReflectShot _shot;

        [SetUp]
        public void SetUp()
        {
            _playfield = new GameObject("Playfield").AddComponent<PlayfieldRenderer>();
            var note = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab").GetComponent<NoteObject>();
            Assert.That(note.TrailSprite, Is.Not.Null);
            _shot = ReflectShot.Create(_playfield, note.TrailSprite, note.TrailMaterial);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_shot.gameObject);
            Object.DestroyImmediate(_playfield.gameObject);
        }

        private int VisibleParts() => _shot.GetComponentsInChildren<Renderer>().Count(r => r.enabled);

        [Test]
        public void TheShotGoesFromTheLastHitToTheRivalOffOneWall([Values(0f, 0.2f, 0.5f, 0.9f, 1f)] float x)
        {
            _shot.Launch(x, Start);
            Assert.That(Vector3.Distance(_shot.GetPositionAt(0f), _playfield.GetWorldPosition(x)), Is.LessThan(1e-3f));
            Assert.That(_shot.GetPositionAt(1f).y, Is.EqualTo(_playfield.RivalLineY).Within(1e-4f));
            Assert.That(NotePathPlanner.ReflectPath(x).WallHits, Is.EqualTo(1));
            Assert.That(NotePathPlanner.ReflectPath(x).Length, Is.GreaterThan(0.5f));
        }

        [Test]
        public void TheShotLandsOneTimeAndThenGoesAway()
        {
            Assert.That(VisibleParts(), Is.Zero);
            _shot.Launch(0.3f, Start);
            Assert.That(_shot.IsInFlight, Is.True);
            Assert.That(_shot.UpdatePosition(Start + 0.5), Is.False);
            Assert.That(VisibleParts(), Is.GreaterThan(10));

            Assert.That(_shot.UpdatePosition(Start + ReflectShot.FlightSec + 0.01), Is.True);
            Assert.That(_shot.IsInFlight, Is.False);
            Assert.That(_shot.UpdatePosition(Start + ReflectShot.FlightSec + 0.02), Is.False);

            _shot.UpdatePosition(Start + ReflectShot.FlightSec + ReflectShot.BurstSec + 0.01);
            Assert.That(VisibleParts(), Is.Zero);
        }

        [Test]
        public void ASlowFrameDoesNotLoseTheLanding()
        {
            _shot.Launch(0.3f, Start);
            Assert.That(_shot.UpdatePosition(Start + 10.0), Is.True);
            Assert.That(VisibleParts(), Is.Zero);
        }

        [Test]
        public void TheShotIsBehindTheNotes()
        {
            Assert.That(_shot.GetComponentsInChildren<Renderer>().Max(r => r.sortingOrder), Is.LessThan(-1));
        }
    }
}

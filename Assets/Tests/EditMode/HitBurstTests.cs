using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks the burst of light at a hit.</summary>
    public class HitBurstTests
    {
        private static readonly Vector3 Place = new Vector3(1f, -3.4f, 0f);
        private PlayfieldRenderer _playfield;

        [SetUp]
        public void SetUp()
        {
            _playfield = new GameObject("Playfield").AddComponent<PlayfieldRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_playfield.gameObject);
        }

        private SpriteRenderer[] Visible()
        {
            HitBurst burst = _playfield.GetComponentInChildren<HitBurst>();
            return burst == null ? new SpriteRenderer[0] : burst.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled).ToArray();
        }

        private float BeamHeight(Judgment grade)
        {
            _playfield.PlayHitBurst(Place, Color.green, grade);
            _playfield.UpdateHitBursts(10.0);
            float height = Visible().Single(r => r.name == "Beam").bounds.size.y;
            _playfield.StopHitBursts();
            return height;
        }

        [Test]
        public void AHitMakesABurstThatEnds()
        {
            _playfield.PlayHitBurst(Place, Color.green, Judgment.Just);
            _playfield.UpdateHitBursts(10.0);
            SpriteRenderer beam = Visible().Single(r => r.name == "Beam");
            Assert.That(beam.bounds.min.y, Is.EqualTo(Place.y).Within(1e-3f), "the beam starts at the hit and goes up");
            Assert.That(beam.bounds.center.x, Is.EqualTo(Place.x).Within(1e-3f));
            Assert.That(beam.sortingOrder, Is.LessThan(2), "the notes are in front of the beam");

            _playfield.UpdateHitBursts(10.0 + HitBurst.DurationSec / 2);
            Assert.That(Visible(), Is.Not.Empty);
            _playfield.UpdateHitBursts(10.01 + HitBurst.DurationSec);
            Assert.That(Visible(), Is.Empty);
        }

        [Test]
        public void ABetterGradeMakesALargerBurst()
        {
            float just = BeamHeight(Judgment.Just);
            float great = BeamHeight(Judgment.Great);
            float good = BeamHeight(Judgment.Good);
            Assert.That(just, Is.GreaterThan(great));
            Assert.That(great, Is.GreaterThan(good));
        }

        [Test]
        public void AMissMakesNoBurst()
        {
            _playfield.PlayHitBurst(Place, Color.red, Judgment.Miss);
            _playfield.UpdateHitBursts(10.0);
            Assert.That(Visible(), Is.Empty);
        }

        [Test]
        public void ABurstDoesNotMoveWhenTheSongTimeStops()
        {
            _playfield.PlayHitBurst(Place, Color.green, Judgment.Just);
            _playfield.UpdateHitBursts(10.0);
            _playfield.UpdateHitBursts(10.1);
            Color before = Visible().Single(r => r.name == "Beam").color;
            for (int i = 0; i < 100; i++)
                _playfield.UpdateHitBursts(10.1);
            Assert.That(Visible().Single(r => r.name == "Beam").color, Is.EqualTo(before));
        }

        [Test]
        public void StopRemovesAllBursts()
        {
            for (int i = 0; i < 20; i++)
                _playfield.PlayHitBurst(Place, Color.green, Judgment.Good);
            _playfield.UpdateHitBursts(10.0);
            Assert.That(Visible(), Is.Not.Empty);
            _playfield.StopHitBursts();
            _playfield.UpdateHitBursts(10.1);
            Assert.That(Visible(), Is.Empty);
        }
    }
}

using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks that the bar of a long note shows when to release it.</summary>
    public class HoldTailTests
    {
        private const double Start = 10.0;
        private const double End = 10.6;
        private GameObject _playfieldObject;
        private PlayfieldRenderer _playfield;
        private NoteObject _note;

        [SetUp]
        public void SetUp()
        {
            _playfieldObject = new GameObject("Playfield");
            _playfield = _playfieldObject.AddComponent<PlayfieldRenderer>();
            _note = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LongNote.prefab")).GetComponent<NoteObject>();
            Init(rival: false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_note.gameObject);
            Object.DestroyImmediate(_playfieldObject);
        }

        private void Init(bool rival)
        {
            var note = new Note { Type = NoteType.Long, X = 0.4f, TimeSec = Start, EndTimeSec = End, IsRival = rival };
            _note.Initialize(note, _playfield, 1.0, 0.4f);
        }

        private LineRenderer Tail => _note.transform.Find("Tail").GetComponent<LineRenderer>();

        private float Length => Vector3.Distance(Tail.GetPosition(0), Tail.GetPosition(Tail.positionCount - 1));

        [Test]
        public void TheEndGetsToTheLineAtTheReleaseTime()
        {
            _note.UpdatePosition(Start);
            _note.MarkHeld();

            // The path is 9 units and takes 1 second.
            foreach (double left in new[] { 0.6, 0.3, 0.1, 0.01 })
            {
                _note.UpdatePosition(End - left);
                Assert.That(Tail.enabled, Is.True);
                Assert.That(Length, Is.EqualTo(9.0 * left).Within(1e-3));
                Assert.That(Tail.GetPosition(0).y, Is.EqualTo(_playfield.JudgmentLineY).Within(1e-4f));
            }

            _note.UpdatePosition(End);
            Assert.That(Tail.enabled, Is.False);
        }

        [Test]
        public void TheBarStartsAtTheNoteDuringTheApproach([Values(false, true)] bool rival)
        {
            Init(rival);
            _note.UpdatePosition(Start - 0.2);
            Assert.That(Vector3.Distance(Tail.GetPosition(0), _note.transform.position), Is.LessThan(1e-4f));
            Assert.That(Length, Is.EqualTo(5.4f).Within(1e-3f));
        }

        [Test]
        public void TheBarIsBrightDuringTheHoldAndDimAfterAMissedStart()
        {
            _note.UpdatePosition(Start);
            float normal = Tail.startColor.a;
            _note.UpdatePosition(Start + Constants.GoodWindow + 0.01);
            Assert.That(Tail.startColor.a, Is.LessThan(normal));

            _note.MarkHeld();
            _note.UpdatePosition(Start + 0.2);
            Assert.That(Tail.startColor.a, Is.GreaterThan(normal));
        }

        [Test]
        public void ANoteFromThePoolHasNoOldBar()
        {
            _note.UpdatePosition(Start);
            _note.ResetState();
            Assert.That(Tail.enabled, Is.False);
        }
    }
}

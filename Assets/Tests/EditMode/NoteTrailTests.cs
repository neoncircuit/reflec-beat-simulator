using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    public class NoteTrailTests
    {
        private const double HitTime = 10.0;
        private GameObject _playfieldObject;
        private NoteObject _note;

        [SetUp]
        public void SetUp()
        {
            _playfieldObject = new GameObject("Playfield");
            var playfield = _playfieldObject.AddComponent<PlayfieldRenderer>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab");
            _note = Object.Instantiate(prefab).GetComponent<NoteObject>();
            // EditMode tests do not call Awake.
            typeof(NoteObject).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_note, null);
            _note.Initialize(new Note { TimeSec = HitTime, X = 0.3f, Type = NoteType.Tap, IsGold = true }, playfield, 1.0, 0.3f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_note.gameObject);
            Object.DestroyImmediate(_playfieldObject);
        }

        private SpriteRenderer[] VisibleDots()
        {
            return _note.GetComponentsInChildren<SpriteRenderer>()
                .Where(dot => dot.name.StartsWith("Trail") && dot.enabled)
                .ToArray();
        }

        [Test]
        public void DotsAreWhereTheNoteWas()
        {
            _note.UpdatePosition(HitTime - 0.4);

            SpriteRenderer[] dots = VisibleDots();
            Assert.That(dots.Length, Is.EqualTo(NoteObject.TrailLength));
            for (int i = 0; i < dots.Length; i++)
            {
                Vector3 past = _note.GetPositionAt(0.6f - (i + 1) * NoteObject.TrailStep);
                Assert.That(Vector3.Distance(dots[i].transform.position, past), Is.LessThan(1e-3f));
            }
        }

        [Test]
        public void NoDotIsBeforeTheStartOfThePath()
        {
            _note.UpdatePosition(HitTime - 1.0);
            Assert.That(VisibleDots(), Is.Empty);

            _note.UpdatePosition(HitTime - 1.0 + 2.5 * NoteObject.TrailStep);
            Assert.That(VisibleDots().Length, Is.EqualTo(2));
        }

        [Test]
        public void ANoteFromThePoolHasNoOldTrail()
        {
            _note.UpdatePosition(HitTime - 0.4);
            _note.ResetState();
            Assert.That(VisibleDots(), Is.Empty);
        }

        [Test]
        public void TheNoteIsOnTheLineAtItsHitTime()
        {
            _note.UpdatePosition(HitTime);
            Assert.That(_note.transform.position.y, Is.EqualTo(_playfieldObject.GetComponent<PlayfieldRenderer>().JudgmentLineY).Within(1e-4f));
        }
    }
}

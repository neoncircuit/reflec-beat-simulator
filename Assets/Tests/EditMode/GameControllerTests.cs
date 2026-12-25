using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    public class GameControllerTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private readonly List<GameObject> _created = new List<GameObject>();
        private GameController _game;
        private PlayfieldRenderer _playfield;

        [SetUp]
        public void SetUp()
        {
            _playfield = Create("Playfield").AddComponent<PlayfieldRenderer>();
            _game = Create("Game").AddComponent<GameController>();
            Set("_score", new Score(2));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
                Object.DestroyImmediate(go);
            _created.Clear();
        }

        [TestCase(0.0, 0.099, 0)]
        [TestCase(0.0, 0.101, 1)]
        [TestCase(0.15, 0.249, 0)]
        [TestCase(0.15, 0.251, 1)]
        [TestCase(-0.05, 0.049, 0)]
        [TestCase(-0.05, 0.051, 1)]
        public void ANoteIsMissedOnlyWhenACalibratedTouchIsTooLate(double inputOffsetSec, double lateSec, int misses)
        {
            Set("_inputOffsetSec", inputOffsetSec);
            Spawn(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 2.0 });

            Call("CheckMisses", 2.0 + lateSec);

            Assert.That(((Score)Get("_score")).MissCount, Is.EqualTo(misses));
        }

        [TestCase(0.249, 0)]
        [TestCase(0.251, 1)]
        public void AHeldNoteWaitsForACalibratedRelease(double lateSec, int misses)
        {
            Set("_inputOffsetSec", 0.15);
            Note note = new Note { Type = NoteType.Long, X = 0.5f, TimeSec = 2.0, EndTimeSec = 3.0 };
            Spawn(note);
            ((HashSet<Note>)Get("_heldLongNotesByNote")).Add(note);

            Call("CheckMisses", 3.0 + lateSec);

            Assert.That(((Score)Get("_score")).MissCount, Is.EqualTo(misses));
        }

        [TestCase(1.99, false)]
        [TestCase(2.0, true)]
        public void ARivalNoteInAPreviewGoesAwayAtItsTarget(double songTime, bool goesAway)
        {
            Spawn(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 2.0, IsRival = true });
            Spawn(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 2.0 });

            Call("RemoveRivalNotesAtTheirTarget", songTime);

            var notes = (List<NoteObject>)Get("_activeNotes");
            Assert.That(notes[0].IsJudged, Is.EqualTo(goesAway));
            Assert.That(notes[1].IsJudged, Is.False, "The player's note stays.");
            Assert.That(((HashSet<Note>)Get("_judgedNotes")).Count, Is.Zero, "A rival note does not count for the result.");
        }

        [Test]
        public void AHeldNoteDoesNotTakeAnotherTouch()
        {
            Note held = new Note { Type = NoteType.Long, X = 0.45f, TimeSec = 2.0, EndTimeSec = 3.0 };
            Note tap = new Note { Type = NoteType.Tap, X = 0.55f, TimeSec = 2.0 };
            Spawn(held);
            Spawn(tap);
            ((HashSet<Note>)Get("_heldLongNotesByNote")).Add(held);

            Note[] candidates = ((IEnumerable<Note>)Call("CollectUnjudgedCandidates")).ToArray();

            Assert.That(candidates, Is.EqualTo(new[] { tap }));
        }

        [TestCase(0.75, 0.75)]
        [TestCase(2.0, 2.0)]
        [TestCase(0.0, Constants.DefaultApproachTime)]
        [TestCase(1.23, Constants.DefaultApproachTime)]
        public void AnUnknownNoteSpeedBecomesTheDefault(double stored, double expected)
        {
            Assert.That(Constants.ApproachTimeOptions[ChartSelectUI.IndexOfApproachTime(stored)], Is.EqualTo(expected));
        }

        private void Spawn(Note note)
        {
            GameObject go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab"));
            _created.Add(go);
            NoteObject noteObject = go.GetComponent<NoteObject>();
            noteObject.Initialize(note, _playfield, 1.0, NotePath.Straight(note.X));
            ((List<NoteObject>)Get("_activeNotes")).Add(noteObject);
        }

        private GameObject Create(string name)
        {
            GameObject go = new GameObject(name);
            _created.Add(go);
            return go;
        }

        private object Get(string field) => typeof(GameController).GetField(field, Private).GetValue(_game);

        private void Set(string field, object value) => typeof(GameController).GetField(field, Private).SetValue(_game, value);

        private object Call(string method, params object[] args) => typeof(GameController).GetMethod(method, Private).Invoke(_game, args);
    }
}

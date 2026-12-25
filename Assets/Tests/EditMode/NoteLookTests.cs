using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks that color shows the owner of a note, and that shape shows its type.</summary>
    public class NoteLookTests
    {
        private static readonly string[] Prefabs = { "TapNote", "LongNote", "VerticalNote", "TopNote", "BigBangNote" };

        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            _created.ForEach(Object.DestroyImmediate);
            _created.Clear();
        }

        private PlayfieldRenderer CreatePlayfield()
        {
            var go = new GameObject("Playfield");
            _created.Add(go);
            return go.AddComponent<PlayfieldRenderer>();
        }

        private static SpriteRenderer Mark(GameObject note) => note.transform.Find("Mark").GetComponent<SpriteRenderer>();

        [Test]
        public void TheMarkHasTheColorOfTheOwner([Values(false, true)] bool rival, [Values(false, true)] bool gold)
        {
            PlayfieldRenderer playfield = CreatePlayfield();
            foreach (string name in Prefabs)
            {
                GameObject go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab"));
                _created.Add(go);
                string type = name.Replace("Note", string.Empty).ToLowerInvariant();
                go.GetComponent<NoteObject>().Initialize(new Note { Type = type, IsRival = rival, IsGold = gold }, playfield, 1.0, NotePath.Straight(0.5f));
                Assert.That(Mark(go).color, Is.EqualTo(rival ? DefaultVisualTheme.Rival : DefaultVisualTheme.Player), name);
                Assert.That(Mark(go).sortingOrder, Is.EqualTo(go.GetComponent<SpriteRenderer>().sortingOrder + 1), name);
            }
        }

        [Test]
        public void EachTypeHasItsOwnShape()
        {
            var shapes = Prefabs.Take(4)
                .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab"))
                .Select(prefab => Mark(prefab).sprite.name)
                .ToArray();
            Assert.That(shapes, Is.Unique);
        }

        [Test]
        public void ARivalTopNoteGoesFromTheLineToItsRivalCircle()
        {
            PlayfieldRenderer playfield = CreatePlayfield();
            GameObject go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TopNote.prefab"));
            _created.Add(go);
            var note = go.GetComponent<NoteObject>();

            note.Initialize(new Note { Type = NoteType.Top, Zone = 2, IsRival = true }, playfield, 1.0, NotePath.Straight(PlayfieldRenderer.GetZoneX(2)));
            Assert.That(note.GetPositionAt(0f), Is.EqualTo(playfield.GetWorldPosition(PlayfieldRenderer.GetZoneX(2))));
            Assert.That(note.GetPositionAt(1f), Is.EqualTo(playfield.GetRivalCirclePosition(2)));

            note.Initialize(new Note { Type = NoteType.Top, Zone = 2 }, playfield, 1.0, NotePath.Straight(PlayfieldRenderer.GetZoneX(2)));
            Assert.That(note.GetPositionAt(1f), Is.EqualTo(playfield.GetTopWorldPosition(2)));
        }

        [Test]
        public void ATopNoteIsGreen()
        {
            Assert.That(DefaultVisualTheme.ColorForBody(new Note { Type = NoteType.Top }), Is.EqualTo(DefaultVisualTheme.NoteTop));
            Assert.That(DefaultVisualTheme.ColorForBody(new Note { Type = NoteType.Top, IsRival = true }), Is.EqualTo(DefaultVisualTheme.NoteTop));
        }

        [Test]
        public void ATouchOnTheScreenGetsTheLayerThatIsThere()
        {
            PlayfieldRenderer playfield = CreatePlayfield();
            var cameraObject = new GameObject("Camera");
            _created.Add(cameraObject);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;

            Vector2 line = camera.WorldToScreenPoint(playfield.GetWorldPosition(0.3f));
            Vector2 circle = camera.WorldToScreenPoint(playfield.GetTopWorldPosition(0));
            Assert.That(playfield.ScreenToLayer(line, camera), Is.EqualTo(TouchLayer.Line));
            Assert.That(playfield.ScreenToLayer(circle, camera), Is.EqualTo(TouchLayer.Circles));
        }

        [Test]
        public void TheLayerBorderIsBetweenTheLineAndTheCircles()
        {
            PlayfieldRenderer playfield = CreatePlayfield();
            Assert.That(playfield.LayerAt(playfield.JudgmentLineY), Is.EqualTo(TouchLayer.Line));
            Assert.That(playfield.LayerAt(-5f), Is.EqualTo(TouchLayer.Line));
            Assert.That(playfield.LayerAt(playfield.TopJudgmentLineY), Is.EqualTo(TouchLayer.Circles));
            // The full circle is on the circle layer.
            Assert.That(playfield.LayerAt(playfield.TopJudgmentLineY - 0.6f), Is.EqualTo(TouchLayer.Circles));
        }
    }
}

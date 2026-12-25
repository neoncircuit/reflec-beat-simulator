using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks the setting that shows, dims, or hides the rival.</summary>
    public class RivalViewTests
    {
        [TestCase("{\"hideRivalVisuals\":true}", RivalView.Hide)]
        [TestCase("{\"hideRivalVisuals\":false}", RivalView.Show)]
        [TestCase("{}", RivalView.Show)]
        [TestCase("{\"hideRivalVisuals\":false,\"rivalView\":1}", RivalView.Dim)]
        [TestCase("{\"rivalView\":9}", RivalView.Show)]
        public void AnOldSettingsFileKeepsItsChoice(string json, RivalView expected)
        {
            Assert.That(JsonUtility.FromJson<SettingsStore.GameSettings>(json).RivalView, Is.EqualTo(expected));
        }

        [Test]
        public void TheChoiceIsTheSameAfterASaveAndALoad([Values] RivalView view)
        {
            string json = JsonUtility.ToJson(new SettingsStore.GameSettings { RivalView = view });
            Assert.That(JsonUtility.FromJson<SettingsStore.GameSettings>(json).RivalView, Is.EqualTo(view));
        }

        [Test]
        public void ATapOnTheRowGoesToTheNextChoice()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChartSelectScene.unity");
            var ui = Object.FindObjectOfType<ChartSelectUI>();
            using var serialized = new SerializedObject(ui);
            var row = (Button)serialized.FindProperty("_rivalViewButton").objectReferenceValue;
            var value = (Text)serialized.FindProperty("_rivalViewLabel").objectReferenceValue;
            Assert.That(row, Is.Not.Null);

            ui.ApplySettings(new SettingsStore.GameSettings { RivalView = RivalView.Show });
            foreach (RivalView expected in new[] { RivalView.Show, RivalView.Dim, RivalView.Hide, RivalView.Show })
            {
                Assert.That(ui.RivalView, Is.EqualTo(expected));
                Assert.That(value.text, Is.EqualTo(expected.ToString()));
                ui.NextRivalView();
            }
        }

        [Test]
        public void DimMakesOnlyTheRivalWeaker()
        {
            var playfieldObject = new GameObject("Playfield");
            GameObject noteObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TapNote.prefab"));
            try
            {
                var playfield = playfieldObject.AddComponent<PlayfieldRenderer>();
                playfield.ShowRivalSide(dim: true);
                Assert.That(playfield.transform.Find("RivalLine").GetComponent<LineRenderer>().startColor.a, Is.LessThan(0.5f));

                var note = noteObject.GetComponent<NoteObject>();
                foreach (bool rival in new[] { false, true })
                {
                    note.Initialize(new Note { Type = NoteType.Tap, X = 0.5f, TimeSec = 2.0, IsRival = rival }, playfield, 1.0, NotePath.Straight(0.5f));
                    note.UpdatePosition(1.6);
                    float[] alphas = noteObject.GetComponentsInChildren<SpriteRenderer>().Where(r => !r.name.StartsWith("Trail")).Select(r => r.color.a).ToArray();
                    Assert.That(alphas.Length, Is.EqualTo(2));
                    Assert.That(alphas, Is.All.EqualTo(rival ? PlayfieldRenderer.DimOpacity : 1f).Within(1e-4f));
                }
            }
            finally
            {
                Object.DestroyImmediate(noteObject);
                Object.DestroyImmediate(playfieldObject);
            }
        }
    }
}

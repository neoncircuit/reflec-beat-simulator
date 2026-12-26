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
    /// <summary>Checks the setting that makes all notes go straight to their targets.</summary>
    public class StraightNotesTests
    {
        [Test]
        public void EachNoteStaysAboveItsTarget()
        {
            var notes = new[]
            {
                new Note { Type = NoteType.Tap, X = 0.2f, TimeSec = 1.0 },
                new Note { Type = NoteType.Tap, X = 0.8f, TimeSec = 2.0, IsGold = true },
                new Note { Type = NoteType.Long, X = 0.6f, TimeSec = 3.0, EndTimeSec = 4.0 },
                new Note { Type = NoteType.Top, Zone = 2, TimeSec = 5.0 },
                new Note { Type = NoteType.Tap, X = 0.4f, TimeSec = 6.0, IsRival = true }
            };

            var paths = NotePathPlanner.PlanStraight(notes);
            Assert.That(paths.Count, Is.EqualTo(notes.Length));
            foreach (Note note in notes)
                Assert.That(paths[note], Is.EqualTo(NotePath.Straight(NotePathPlanner.TargetX(note))));
        }

        [TestCase("{}", false)]
        [TestCase("{\"straightNotes\":true}", true)]
        public void ASettingsFileKeepsTheChoice(string json, bool expected)
        {
            var settings = JsonUtility.FromJson<SettingsStore.GameSettings>(json);
            Assert.That(settings.StraightNotes, Is.EqualTo(expected));
            Assert.That(JsonUtility.FromJson<SettingsStore.GameSettings>(JsonUtility.ToJson(settings)).StraightNotes, Is.EqualTo(expected));
        }

        [Test]
        public void ANewSessionStartsWithAngles()
        {
            ChartSession.StraightNotes = true;
            ChartSession.Clear();
            Assert.That(ChartSession.StraightNotes, Is.False);
        }

        [Test]
        public void ATapOnTheRowChangesTheChoice()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChartSelectScene.unity");
            var ui = Object.FindObjectOfType<ChartSelectUI>();
            using var serialized = new SerializedObject(ui);
            var row = (Button)serialized.FindProperty("_notePathsButton").objectReferenceValue;
            var value = (Text)serialized.FindProperty("_notePathsLabel").objectReferenceValue;
            Assert.That(row, Is.Not.Null);
            Assert.That(value.transform.parent, Is.EqualTo(row.transform));
            Assert.That(row.transform.Find("Label").GetComponent<Text>().text, Is.EqualTo("Note paths"));

            ui.ApplySettings(new SettingsStore.GameSettings());
            Assert.That(value.text, Is.EqualTo("Angled"));
            ui.NextNotePaths();
            Assert.That(ui.StraightNotes, Is.True);
            Assert.That(value.text, Is.EqualTo("Straight"));
            ui.NextNotePaths();
            Assert.That(ui.StraightNotes, Is.False);
        }

        [Test]
        public void TheSettingsRowsDoNotOverlap()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChartSelectScene.unity");
            var panel = (RectTransform)GameObject.Find("PlaySettings").transform;
            RectTransform[] parts = panel.Cast<RectTransform>().OrderByDescending(p => p.anchoredPosition.y).ToArray();
            for (int i = 1; i < parts.Length; i++)
                Assert.That(parts[i].anchoredPosition.y, Is.LessThanOrEqualTo(parts[i - 1].anchoredPosition.y - parts[i - 1].sizeDelta.y + 0.5f), parts[i].name);
            RectTransform last = parts[parts.Length - 1];
            Assert.That(last.sizeDelta.y - last.anchoredPosition.y, Is.LessThan(panel.sizeDelta.y));
        }
    }
}

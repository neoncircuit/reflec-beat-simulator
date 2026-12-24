using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Finds UI that is off the screen or has no size, on the shapes of screen that tablets use.</summary>
    public class SceneLayoutTests
    {
        [Test]
        public void TextAndButtonsAreFullyOnTheScreen(
            [Values("ChartSelectScene", "GameplayScene", "CalibrationScene")] string scene,
            [Values(1080f, 1200f)] float height)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
            Canvas canvas = Object.FindObjectsOfType<Canvas>().Single(c => c.name == "Canvas");
            var screen = new GameObject("Screen", typeof(RectTransform)).GetComponent<RectTransform>();
            screen.sizeDelta = new Vector2(1920f, height);

            // Move the UI to a rectangle with the size of the test screen.
            foreach (Transform child in canvas.transform.Cast<Transform>().ToArray())
                child.SetParent(screen, false);

            var corners = new Vector3[4];
            foreach (Graphic graphic in screen.GetComponentsInChildren<Graphic>(true))
            {
                bool matters = graphic is Text || graphic.GetComponent<Selectable>() != null;
                if (!matters || graphic.name == "JudgmentText")
                    continue;

                graphic.rectTransform.GetWorldCorners(corners);
                string name = $"{graphic.transform.parent.name}/{graphic.name}";
                Assert.That(corners[2].x - corners[0].x, Is.GreaterThan(0f), name);
                Assert.That(corners[0].x, Is.GreaterThanOrEqualTo(-960f), name);
                Assert.That(corners[2].x, Is.LessThanOrEqualTo(960f), name);
                Assert.That(corners[0].y, Is.GreaterThanOrEqualTo(-height / 2f), name);
                Assert.That(corners[2].y, Is.LessThanOrEqualTo(height / 2f), name);
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        [Test]
        public void SongCardKeepsItsHeightInTheList()
        {
            var card = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ChartButton.prefab");
            Assert.That(card.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThan(100f));
        }
    }
}

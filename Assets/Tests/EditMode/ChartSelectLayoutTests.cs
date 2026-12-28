using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks that the parts of the song menu fit on tablets and on phones in landscape.</summary>
    public class ChartSelectLayoutTests
    {
        private RectTransform _screen;
        private ChartSelectLayout _layout;

        [SetUp]
        public void OpenTheMenu()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChartSelectScene.unity");
            _layout = Object.FindObjectOfType<ChartSelectLayout>();
            // A plain parent gives the menu the size of the screen in the test.
            _screen = new GameObject("Screen", typeof(RectTransform)).GetComponent<RectTransform>();
            _layout.transform.SetParent(_screen, false);
        }

        [TestCase(1440f, TestName = "MenuFits_Tablet4To3")]
        [TestCase(1200f, TestName = "MenuFits_Tablet16To10")]
        [TestCase(1080f, TestName = "MenuFits_Phone16To9")]
        [TestCase(864f, TestName = "MenuFits_Phone20To9")]
        [TestCase(823f, TestName = "MenuFits_Phone21To9")]
        public void AllPartsAreOnTheScreenAndApart(float height)
        {
            Show(height);
            Rect screen = Area(_screen);
            RectTransform settings = Find("PlaySettings");
            RectTransform[] rows = settings.Cast<RectTransform>().OrderByDescending(p => Area(p).yMax).ToArray();
            Assert.That(rows.Length, Is.EqualTo(6), "the title and five rows");
            foreach (RectTransform row in rows)
                AssertInside(Area(settings), row);
            for (int i = 1; i < rows.Length; i++)
                Assert.That(Area(rows[i]).yMax, Is.LessThanOrEqualTo(Area(rows[i - 1]).yMin + 0.5f), rows[i].name);

            // On a tablet, the calibrate button is in the settings panel, below the rows.
            RectTransform[] parts = { rows[rows.Length - 1], Find("CalibrateButton"), Find("AddSongsButton"), Find("TitleText"), Find("PlayButton"), Find("SongList") };
            foreach (RectTransform part in parts)
                AssertInside(screen, part);
            foreach (RectTransform part in parts)
                foreach (RectTransform other in parts.Where(p => p != part))
                    Assert.That(Area(part).Overlaps(Area(other)), Is.False, $"{part.name} covers {other.name}");

            Assert.That(Area(settings).Overlaps(Area(Find("PlayButton"))), Is.False);
            AssertInside(screen, settings);
        }

        [Test]
        public void ATabletKeepsTheLayoutOfTheSceneAfterAPhoneSize()
        {
            Vector2[] before = Positions();
            Show(864f);
            Assert.That(Positions(), Is.Not.EqualTo(before));
            Show(1200f);
            Assert.That(Positions(), Is.EqualTo(before));
        }

        [TestCase(1440f)]
        [TestCase(1200f)]
        [TestCase(1080f)]
        [TestCase(823f)]
        public void RemoveHasItsOwnPlace(float height)
        {
            Show(height);
            Vector2 addSongs = Area(Find("AddSongsButton")).position;
            Assert.That(Find("RemoveButton").gameObject.activeSelf, Is.False);

            _layout.ShowRemove(true);
            _layout.Apply(height);

            RectTransform[] parts = { Find("RemoveButton"), Find("CalibrateButton"), Find("AddSongsButton"), Find("TitleText"), Find("PlayButton"), Find("SongList"), Find("PlaySettings/SyncCheckToggle") };
            Assert.That(parts[0].gameObject.activeSelf, Is.True);
            foreach (RectTransform part in parts)
                AssertInside(Area(_screen), part);
            foreach (RectTransform part in parts)
                foreach (RectTransform other in parts.Where(p => p != part))
                    Assert.That(Area(part).Overlaps(Area(other)), Is.False, $"{part.name} covers {other.name}");
            Assert.That(Area(Find("AddSongsButton")).position, Is.EqualTo(addSongs));
        }

        [TestCase(1200f)]
        [TestCase(823f)]
        public void TheAddSongsPanelFitsOnTheScreen(float height)
        {
            Transform ui = Object.FindObjectOfType<AddSongsUI>().transform;
            ui.SetParent(_screen, false);
            Show(height);
            AssertInside(Area(_screen), (RectTransform)ui.Find("AddSongsPanel/Card"));
        }

        private Vector2[] Positions()
        {
            return _layout.GetComponentsInChildren<RectTransform>(true).SelectMany(r => new[] { r.anchoredPosition, r.sizeDelta }).ToArray();
        }

        private void Show(float height)
        {
            _screen.sizeDelta = new Vector2(1920f, height);
            _layout.Apply(height);
        }

        private RectTransform Find(string name)
        {
            return (RectTransform)_layout.transform.Find(name);
        }

        private static void AssertInside(Rect outer, RectTransform part)
        {
            Assert.That(part, Is.Not.Null);
            Rect area = Area(part);
            Assert.That(area.xMin >= outer.xMin - 0.5f && area.xMax <= outer.xMax + 0.5f && area.yMin >= outer.yMin - 0.5f && area.yMax <= outer.yMax + 0.5f,
                Is.True, $"{part.name}: {area} is not in {outer}");
        }

        private static Rect Area(RectTransform part)
        {
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}

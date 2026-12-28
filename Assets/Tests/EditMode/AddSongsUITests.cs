using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using NUnit.Framework;
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks the panel that shows the songs of a song file.</summary>
    public class AddSongsUITests
    {
        private AddSongsUI _ui;
        private string _zip;

        [SetUp]
        public void OpenTheMenu()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChartSelectScene.unity");
            _ui = Object.FindObjectOfType<AddSongsUI>();
            _zip = Path.Combine(Path.GetTempPath(), "rb-ui-" + Path.GetRandomFileName() + ".zip");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_zip);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        private SongPack OpenPack(params string[] titles)
        {
            using (ZipArchive archive = ZipFile.Open(_zip, ZipArchiveMode.Create))
            {
                for (int i = 0; i < titles.Length; i++)
                {
                    Write(archive, $"song{i}/a.wav", "RIFF music");
                    Write(archive, $"song{i}/a.rbchart.json", $@"{{ ""version"": 1,
                        ""meta"": {{ ""title"": ""{titles[i]}"", ""artist"": ""A"", ""charter"": ""C"", ""audioFile"": ""a.wav"", ""difficulty"": ""EASY"", ""level"": {i + 1} }},
                        ""timing"": {{ ""ppq"": 480, ""audioOffsetMs"": 0, ""bpmChanges"": [{{ ""tick"": 0, ""bpm"": 120 }}] }},
                        ""notes"": [{{ ""tick"": 960, ""type"": ""tap"", ""x"": 0.5 }}] }}");
                }
            }

            return SongPack.Open(_zip);
        }

        private static void Write(ZipArchive archive, string name, string text)
        {
            using Stream stream = archive.CreateEntry(name).Open();
            byte[] data = Encoding.UTF8.GetBytes(text);
            stream.Write(data, 0, data.Length);
        }

        private string[] VisibleTexts()
        {
            return _ui.GetComponentsInChildren<Text>().Select(t => t.text).Where(t => t.Length > 0).ToArray();
        }

        [Test]
        public void IsHiddenAtTheStart()
        {
            Assert.That(VisibleTexts(), Is.Empty);
        }

        [Test]
        public void ShowsEachSongAndTheNumber()
        {
            using SongPack pack = OpenPack("First", "Second");

            _ui.ShowSongs("comets.zip", pack, new SongPackSong[0], new SongPackSong[0]);

            string[] texts = VisibleTexts();
            Assert.That(texts, Does.Contain("Add these songs?").And.Contain("Add 2 songs").And.Contain("Cancel"));
            Assert.That(texts, Does.Contain("First").And.Contain("Level 1").And.Contain("Second").And.Contain("Level 2"));
            Assert.That(texts.Count(t => t == "Ready to play"), Is.EqualTo(2));
            Assert.That(texts, Has.Some.StartsWith("From comets.zip"));
        }

        [Test]
        public void SaysWhichSongIsReplaced()
        {
            using SongPack pack = OpenPack("First", "Second");

            _ui.ShowSongs("", pack, new[] { pack.Songs[1] }, new SongPackSong[0]);

            string[] texts = VisibleTexts();
            Assert.That(texts, Does.Contain("Add and replace"));
            Assert.That(texts.Count(t => t == "Replaces your version"), Is.EqualTo(1));
        }

        [Test]
        public void AnErrorAfterAListShowsOnlyTheError()
        {
            using (SongPack pack = OpenPack("First"))
                _ui.ShowSongs("comets.zip", pack, new SongPackSong[0], new SongPackSong[0]);
            Assert.That(VisibleTexts(), Does.Contain("Add this song?").And.Contain("Add song"));

            _ui.ShowError("Songs not added", "comets.zip", "The file is damaged.");
            Assert.That(VisibleTexts(), Is.EquivalentTo(new[] { "Songs not added", "From comets.zip", "The file is damaged.", "Close" }));

            _ui.ShowBusy("Add songs", "Adding songs...");
            Assert.That(VisibleTexts(), Is.EquivalentTo(new[] { "Add songs", "Adding songs..." }));

            _ui.Hide();
            Assert.That(VisibleTexts(), Is.Empty);
        }

        [Test]
        public void AsksBeforeASongIsRemoved()
        {
            using (SongPack pack = OpenPack("First"))
                _ui.ShowSongs("comets.zip", pack, new SongPackSong[0], new SongPackSong[0]);

            _ui.ShowRemove("Second");

            string[] texts = VisibleTexts();
            Assert.That(texts, Does.Contain("Remove this song?").And.Contain("Second").And.Contain("Remove").And.Contain("Cancel"));
            Assert.That(texts, Does.Not.Contain("First"));
        }

        [TestCase(0, false, false, "Ready to play")]
        [TestCase(1, false, false, "1 place may be hard to play")]
        [TestCase(3, false, false, "3 places may be hard to play")]
        [TestCase(0, true, false, "Replaces your version")]
        [TestCase(2, true, false, "Replaces your version. 2 places may be hard to play")]
        [TestCase(0, true, true, "Replaces your version and clears its score")]
        public void TellsTheStatusOfASong(int problems, bool isReplaced, bool losesScore, string expected)
        {
            Assert.That(AddSongsUI.StatusOf(problems, isReplaced, losesScore), Is.EqualTo(expected));
        }

        /// <summary>A title comes from another person, so it must not change the look of the menu.</summary>
        [Test]
        public void TitlesCannotHaveFormatCodes()
        {
            var card = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ChartButton.prefab");
            Text[] texts = Object.FindObjectsOfType<Text>(true).Concat(card.GetComponentsInChildren<Text>(true)).ToArray();
            Assert.That(texts, Is.Not.Empty);
            Assert.That(texts.Where(t => t.supportRichText).Select(t => t.name), Is.Empty);
        }

        [Test]
        public void TheGameUsesTheJavaClassOfThePicker()
        {
            string java = File.ReadAllText("Assets/Plugins/Android/SongFilePicker.java");
            Assert.That(java, Does.Contain("package com.neoncircuit.reflecbeat;").And.Contain("class SongFilePicker"));
            foreach (string method in new[] { "void pick(final Activity activity, String path, long limit)", "String getResult()", "String getFileName()" })
                Assert.That(java, Does.Contain("public static " + method));
        }
    }
}

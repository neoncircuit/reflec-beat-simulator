using System.IO;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.EditorTools;

namespace ReflecBeatSimulator.Tests.EditMode
{
    public class ChartAuthoringToolsTests
    {
        private string _root;
        private string _audio;

        [SetUp]
        public void SetUp()
        {
            string temp = Path.Combine(Path.GetTempPath(), "rb-authoring-" + Path.GetRandomFileName());
            _root = Path.Combine(temp, "charts");
            Directory.CreateDirectory(temp);
            _audio = Path.Combine(temp, "beat.wav");
            File.WriteAllText(_audio, "new audio");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(Path.GetDirectoryName(_root), recursive: true);
        }

        [Test]
        public void CreatesAChartThatParses()
        {
            string directory = ChartAuthoringTools.CreateChartFolder("My Song", _audio, out string error, _root);

            Assert.That(error, Is.Null);
            Chart chart = ChartParser.Parse(File.ReadAllText(Path.Combine(directory, "My Song.rbchart.json")));
            Assert.That(chart.Meta.Title, Is.EqualTo("My Song"));
            Assert.That(File.Exists(Path.Combine(directory, "beat.wav")), Is.True);
        }

        [TestCase("My/Song")]
        [TestCase("My_Song")]
        public void DoesNotChangeAnExistingChart(string secondName)
        {
            string directory = ChartAuthoringTools.CreateChartFolder("My_Song", _audio, out _, _root);
            string chartPath = Path.Combine(directory, "My_Song.rbchart.json");
            string audioPath = Path.Combine(directory, "beat.wav");
            File.WriteAllText(chartPath, "my notes");
            File.WriteAllText(audioPath, "my audio");

            string result = ChartAuthoringTools.CreateChartFolder(secondName, _audio, out string error, _root);

            Assert.That(result, Is.Null);
            Assert.That(error, Does.Contain("already exists"));
            Assert.That(File.ReadAllText(chartPath), Is.EqualTo("my notes"));
            Assert.That(File.ReadAllText(audioPath), Is.EqualTo("my audio"));
        }

        [Test]
        public void UsesAnEmptyFolder()
        {
            Directory.CreateDirectory(Path.Combine(_root, "Empty"));
            Assert.That(ChartAuthoringTools.CreateChartFolder("Empty", _audio, out string error, _root), Is.Not.Null, error);
        }

        [TestCase("", "name must not be empty")]
        [TestCase("...", "only invalid characters")]
        public void ExplainsABadName(string name, string expected)
        {
            Assert.That(ChartAuthoringTools.CreateChartFolder(name, _audio, out string error, _root), Is.Null);
            Assert.That(error, Does.Contain(expected));
        }

        [Test]
        public void ExplainsAMissingAudioFile()
        {
            Assert.That(ChartAuthoringTools.CreateChartFolder("A", _audio + ".missing", out string error, _root), Is.Null);
            Assert.That(error, Does.Contain("Audio file not found"));
        }
    }
}

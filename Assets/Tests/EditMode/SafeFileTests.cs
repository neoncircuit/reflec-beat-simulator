using System;
using System.IO;
using NUnit.Framework;
using ReflecBeatSimulator.Gameplay;

namespace ReflecBeatSimulator.Tests
{
    public class SafeFileTests
    {
        [Serializable]
        private class Data
        {
            public int value;
        }

        private string _folder;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "SafeFileTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, "data.json");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_folder, recursive: true);
        }

        [Test]
        public void SaveThenLoad_ReturnsTheData()
        {
            Assert.That(SafeFile.SaveJson(_path, new Data { value = 1 }), Is.True);
            Assert.That(SafeFile.SaveJson(_path, new Data { value = 2 }), Is.True);

            Assert.That(SafeFile.LoadJson<Data>(_path).value, Is.EqualTo(2));
            Assert.That(Directory.GetFiles(_folder), Has.Length.EqualTo(1), "The temporary file must not stay.");
        }

        [Test]
        public void Load_ReturnsNullWithoutAFile()
        {
            Assert.That(SafeFile.LoadJson<Data>(_path), Is.Null);
        }

        [TestCase("")]
        [TestCase("{\"val")]
        [TestCase("not json")]
        public void Load_ReturnsNullForADamagedFile(string text)
        {
            File.WriteAllText(_path, text);
            Assert.That(SafeFile.LoadJson<Data>(_path), Is.Null);
        }

        [Test]
        public void Load_KeepsTheDamagedFileUnderAnotherName()
        {
            File.WriteAllText(_path, "{\"val");
            SafeFile.LoadJson<Data>(_path);

            Assert.That(File.Exists(_path), Is.False);
            Assert.That(File.ReadAllText(_path + SafeFile.DamagedSuffix), Is.EqualTo("{\"val"));
        }

        [Test]
        public void Save_ReturnsFalseWhenTheFolderDoesNotExist()
        {
            Assert.That(SafeFile.SaveJson(Path.Combine(_folder, "missing", "data.json"), new Data()), Is.False);
        }

        [Test]
        public void Replace_KeepsTheOldFileWhenTheWriteStops()
        {
            File.WriteAllText(_path, "old");
            Assert.Throws<IOException>(() => SafeFile.Replace(_path, temp =>
            {
                File.WriteAllText(temp, "ha");
                throw new IOException("disk full");
            }));

            Assert.That(File.ReadAllText(_path), Is.EqualTo("old"));
        }
    }
}

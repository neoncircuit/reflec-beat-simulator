using System.IO;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;

namespace ReflecBeatSimulator.Tests
{
    public class HighScoreStoreTests
    {
        private static string Folder(string name) => Path.Combine(Application.persistentDataPath, "charts", "rb-score-test-" + name);

        [TearDown]
        public void TearDown()
        {
            HighScoreStore.Remove(new[] { Folder("a"), Folder("b") });
        }

        /// <summary>The store is a file of the player, so this test uses names that no song has.</summary>
        [Test]
        public void RemovesOnlyTheScoresOfTheseSongs()
        {
            HighScoreStore.SaveIfBetter(Folder("a"), new Score(1));
            HighScoreStore.SaveIfBetter(Folder("b"), new Score(1));
            Assert.That(HighScoreStore.LoadBest(Folder("a")), Is.Not.Null);

            HighScoreStore.Remove(new[] { Folder("a").Replace('/', '\\') });

            Assert.That(HighScoreStore.LoadBest(Folder("a")), Is.Null);
            Assert.That(HighScoreStore.LoadBest(Folder("b")), Is.Not.Null);
        }
    }
}

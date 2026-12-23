using System.IO;
using System.Linq;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using UnityEditor;
using UnityEngine;

namespace ReflecBeatSimulator.Tests.EditMode
{
    /// <summary>Keeps facts in README.md the same as the project.</summary>
    public class ReadmeTests
    {
        private static string Readme => File.ReadAllText(Path.Combine(Application.dataPath, "..", "README.md"));

        [Test]
        public void JudgmentWindowsMatchTheConstants()
        {
            Assert.That(Readme, Does.Contain(WindowText("JUST", Constants.JustWindow)));
            Assert.That(Readme, Does.Contain(WindowText("GREAT", Constants.GreatWindow)));
            Assert.That(Readme, Does.Contain(WindowText("GOOD", Constants.GoodWindow)));

            int[] ms = new[] { Constants.JustWindow, Constants.GreatWindow, Constants.GoodWindow }
                .Select(seconds => (int)System.Math.Round(seconds * 1000.0))
                .ToArray();
            Assert.That(string.Join(" ", Readme.Split()), Does.Contain(
                $"JUST is within {ms[0]} ms of the correct time, GREAT is within {ms[1]} ms, and GOOD is within {ms[2]} ms"));
        }

        [Test]
        public void EditorVersionAndMenuItemsExist()
        {
            string version = File.ReadAllLines(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectVersion.txt"))[0]
                .Replace("m_EditorVersion: ", string.Empty).Trim();
            Assert.That(Readme, Does.Contain($"Unity Editor **{version}**"));

            string[] menuItems = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .SelectMany(m => m.GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>())
                .Select(item => item.menuItem)
                .ToArray();
            Assert.That(menuItems, Does.Contain("Reflec Beat/Build M1 Scenes"));
            Assert.That(menuItems, Does.Contain("Reflec Beat/Apply M8 Build Settings"));
        }

        private static string WindowText(string grade, double window)
        {
            return $"`{grade}`: ±{window.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}s";
        }
    }
}

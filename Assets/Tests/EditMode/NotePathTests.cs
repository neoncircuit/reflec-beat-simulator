using NUnit.Framework;
using ReflecBeatSimulator.Core;

namespace ReflecBeatSimulator.Tests
{
    /// <summary>Checks that a note moves like a puck: straight, at a constant speed, and off the walls.</summary>
    public class NotePathTests
    {
        private const float Left = NotePath.WallMargin;
        private const float Right = 1f - NotePath.WallMargin;

        [Test]
        public void AStraightPathDoesNotMoveSideways([Values(0f, 0.02f, 0.4f, 1f)] float x)
        {
            NotePath path = NotePath.Straight(x);
            foreach (float progress in new[] { -0.5f, 0f, 0.3f, 1f, 2f })
                Assert.That(path.At(progress), Is.EqualTo(x).Within(1e-6f));
        }

        [Test]
        public void APathWithoutWallsIsALine()
        {
            var path = new NotePath(0.8f, 0.2f);
            Assert.That(path.At(0f), Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(path.At(0.25f), Is.EqualTo(0.65f).Within(1e-6f));
            Assert.That(path.At(1f), Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(path.WallHitsAt(1f), Is.Zero);
        }

        [TestCase(0.3f, 0.3f, 1, false)]
        [TestCase(0.3f, 0.7f, 1, true)]
        [TestCase(0.2f, 0.4f, 2, false)]
        [TestCase(0.8f, 0.6f, 2, true)]
        [TestCase(0.5f, 0.5f, 3, true)]
        public void ANoteReflectsOffTheWallsAtAConstantSpeed(float start, float end, int walls, bool rightFirst)
        {
            var path = new NotePath(start, end, walls, rightFirst);
            const int Steps = 2000;
            float before = path.At(0f);
            int hits = 0;
            Assert.That(before, Is.EqualTo(start).Within(1e-6f));
            for (int i = 1; i <= Steps; i++)
            {
                float progress = i / (float)Steps;
                float x = path.At(progress);
                Assert.That(x, Is.InRange(Left - 1e-5f, Right + 1e-5f));

                int now = path.WallHitsAt(progress);
                if (now == hits)
                {
                    Assert.That(System.Math.Abs(x - before), Is.EqualTo(path.Length / Steps).Within(1e-5f), $"Speed at {progress}");
                }
                else
                {
                    Assert.That(now, Is.EqualTo(hits + 1));
                    bool rightWall = rightFirst == (hits % 2 == 0);
                    Assert.That(x, Is.EqualTo(rightWall ? Right : Left).Within(path.Length / Steps), "A hit is at a wall.");
                    hits = now;
                }

                before = x;
            }

            Assert.That(hits, Is.EqualTo(walls));
            Assert.That(before, Is.EqualTo(end).Within(1e-6f));
        }
    }
}

using NUnit.Framework;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;

namespace ReflecBeatSimulator.Tests.EditMode
{
    public class ChartSessionTests
    {
        [SetUp]
        [TearDown]
        public void Reset()
        {
            ChartSession.Clear();
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        public void UsesAutoplayForAutoplayOrSyncCheck(bool autoplay, bool syncCheck, bool expected)
        {
            ChartSession.Autoplay = autoplay;
            ChartSession.SyncCheck = syncCheck;

            Assert.That(ChartSession.UsesAutoplay, Is.EqualTo(expected));
        }

        [Test]
        public void PreviewUsesAutoplayUnlessItIsTurnedOff()
        {
            ChartSession.SetPreview(new Chart(), null, 0.0, 10.0);
            Assert.That(ChartSession.UsesAutoplay, Is.True);

            ChartSession.Autoplay = false;
            Assert.That(ChartSession.IsPreview, Is.True);
            Assert.That(ChartSession.UsesAutoplay, Is.False);
        }
    }
}

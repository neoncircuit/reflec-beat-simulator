using NUnit.Framework;
using ReflecBeatSimulator.Core;

namespace ReflecBeatSimulator.Tests
{
    public class ResumePlanTests
    {
        [Test]
        public void TheSongContinuesFromTheSamePointAfterTheCountIn()
        {
            var plan = new ResumePlan(nowDspTime: 100.0, countInSec: 3.0, playedSec: 20.0, clipStartSec: 0.0, clipLengthSec: 57.0);

            Assert.That(plan.ContinueDspTime, Is.EqualTo(103.0));
            Assert.That(plan.ContinueDspTime - plan.SongStartDspTime, Is.EqualTo(20.0).Within(1e-9));
            Assert.That(plan.AudioDspTime, Is.EqualTo(103.0));
            Assert.That(plan.ClipPositionSec, Is.EqualTo(20.0));
            Assert.That(plan.HasAudio, Is.True);
        }

        [Test]
        public void APreviewContinuesInsideItsSection()
        {
            var plan = new ResumePlan(100.0, 3.0, playedSec: 4.0, clipStartSec: 30.0, clipLengthSec: 57.0);
            Assert.That(plan.ClipPositionSec, Is.EqualTo(34.0));
        }

        [Test]
        public void APauseBeforeTheMusicKeepsTheRestOfTheWait()
        {
            var plan = new ResumePlan(100.0, 3.0, playedSec: -0.25, clipStartSec: 0.0, clipLengthSec: 57.0);

            Assert.That(plan.ContinueDspTime, Is.EqualTo(103.0));
            Assert.That(plan.AudioDspTime, Is.EqualTo(103.25));
            Assert.That(plan.SongStartDspTime, Is.EqualTo(103.25));
            Assert.That(plan.ClipPositionSec, Is.EqualTo(0.0));
        }

        [Test]
        public void ThereIsNoMusicAfterTheEndOfTheClip()
        {
            Assert.That(new ResumePlan(100.0, 3.0, playedSec: 58.0, clipStartSec: 0.0, clipLengthSec: 57.0).HasAudio, Is.False);
        }

        [TestCase(0.5, TouchLayer.Line, true)]
        [TestCase(0.56, TouchLayer.Line, true)]
        [TestCase(0.6, TouchLayer.Line, false)]
        [TestCase(0.5, TouchLayer.Circles, false)]
        public void AHeldNoteTakesOnlyAFingerNearIt(double x, TouchLayer layer, bool expected)
        {
            Note note = new Note { Type = NoteType.Long, X = 0.5f };
            Assert.That(Judge.CanHold(note, x, layer), Is.EqualTo(expected));
        }
    }
}

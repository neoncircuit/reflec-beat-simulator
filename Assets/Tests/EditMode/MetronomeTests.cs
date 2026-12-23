using System;
using System.Collections.Generic;
using NUnit.Framework;
using ReflecBeatSimulator.Audio;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ReflecBeatSimulator.Tests.EditMode
{
    public class MetronomeTests
    {
        private const double Start = 100.0;
        private GameObject _gameObject;
        private AudioSource _source;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("MetronomeTests");
            _source = _gameObject.AddComponent<AudioSource>();
            _now = Start - 0.5;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        private Metronome Create(int samples = 44100)
        {
            AudioClip clip = AudioClip.Create("Clicks", samples, 1, 44100, false);
            return new Metronome(_source, clip, 120.0, Start, () => _now);
        }

        [Test]
        public void KeepsGoingForMoreBeatsThanTheCalibrationNeeds()
        {
            Metronome metronome = Create();
            var beats = new List<int>();
            metronome.BeatStarted += beats.Add;

            for (int frame = 0; frame <= 60 * 60; frame++)
            {
                _now = Start + frame / 60.0;
                metronome.Update();
            }

            // One minute at 120 BPM, and the beat at the end.
            Assert.That(beats.Count, Is.EqualTo(121));
            Assert.That(beats, Is.Ordered.And.Unique);
            Assert.That(_source.loop, Is.True);
        }

        [Test]
        public void RaisesABeatAtItsTimeAndNotBefore()
        {
            Metronome metronome = Create();
            int last = 0;
            metronome.BeatStarted += beat => last = beat;

            metronome.Update();
            Assert.That(last, Is.EqualTo(0));

            _now = Start;
            metronome.Update();
            Assert.That(last, Is.EqualTo(1));

            _now = Start + 0.499;
            metronome.Update();
            Assert.That(last, Is.EqualTo(1));

            _now = Start + 0.5;
            metronome.Update();
            Assert.That(last, Is.EqualTo(2));
        }

        [Test]
        public void RejectsATrackThatDoesNotLoopOnTheBeat()
        {
            Assert.Throws<ArgumentException>(() => Create(44100 + 100));
        }

        [Test]
        public void TheCalibrationTrackLoopsOnTheBeat()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/PlaceholderBeat.wav");
            Assert.DoesNotThrow(() => new Metronome(_source, clip, 120.0, Start, () => _now));
        }
    }
}

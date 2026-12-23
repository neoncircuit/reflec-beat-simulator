using System;
using UnityEngine;

namespace ReflecBeatSimulator.Audio
{
    /// <summary>
    /// Plays a looped click track on the DSP clock until it is stopped. The track is
    /// scheduled one time only: a second PlayScheduled on the same AudioSource would
    /// cut the click that is playing.
    /// </summary>
    public sealed class Metronome
    {
        private readonly AudioSource _source;
        private readonly Func<double> _getDspTime;
        private readonly double _secondsPerBeat;
        private readonly double _startDspTime;
        private int _beatCount;

        /// <summary>Creates a metronome and schedules its click track.</summary>
        /// <param name="source">AudioSource that plays the track.</param>
        /// <param name="clickTrack">Clip with a click on each beat. Its length must be a whole number of beats.</param>
        /// <param name="bpm">Beats per minute of the track.</param>
        /// <param name="startDspTime">DSP time of the first click.</param>
        /// <param name="getDspTime">DSP time provider for tests; null for <see cref="AudioSettings.dspTime"/>.</param>
        public Metronome(AudioSource source, AudioClip clickTrack, double bpm, double startDspTime, Func<double> getDspTime = null)
        {
            if (bpm <= 0.0)
                throw new ArgumentException("BPM must be positive", nameof(bpm));
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (clickTrack == null)
                throw new ArgumentNullException(nameof(clickTrack));

            _secondsPerBeat = 60.0 / bpm;
            double samplesPerBeat = clickTrack.frequency * _secondsPerBeat;
            // Within one sample, so that the loop stays on the beat.
            double beats = Math.Round(clickTrack.samples / samplesPerBeat);
            if (beats < 1.0 || Math.Abs(clickTrack.samples - beats * samplesPerBeat) > 1.0)
                throw new ArgumentException("The click track must be a whole number of beats long.", nameof(clickTrack));

            _source = source;
            _startDspTime = startDspTime;
            _getDspTime = getDspTime ?? (() => AudioSettings.dspTime);

            _source.clip = clickTrack;
            _source.loop = true;
            _source.PlayScheduled(startDspTime);
        }

        /// <summary>Raised once for each beat when its time comes. The first beat is 1.</summary>
        public event Action<int> BeatStarted;

        /// <summary>Raises <see cref="BeatStarted"/> for new beats. Call from Update once per frame.</summary>
        public void Update()
        {
            double elapsed = _getDspTime() - _startDspTime;
            while (_beatCount * _secondsPerBeat <= elapsed)
            {
                _beatCount++;
                BeatStarted?.Invoke(_beatCount);
            }
        }

        /// <summary>Stops the click track, also before it has started.</summary>
        public void Stop()
        {
            // The source can be destroyed first when the scene closes.
            if (_source != null)
                _source.Stop();
        }
    }
}

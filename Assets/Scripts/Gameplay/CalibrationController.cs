using System;
using System.Collections.Generic;
using ReflecBeatSimulator.Audio;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// Runs the M0 calibration ritual: plays a metronome, collects tap deltas,
    /// and persists the average as the device input offset.
    /// </summary>
    public sealed class CalibrationController : MonoBehaviour
    {
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _tickClip;
        [SerializeField] private double _bpm = 120.0;
        [SerializeField] private CalibrationUI _ui;
        [SerializeField] private CalibrationBeatMarker _beatMarker;

        private SongClock _songClock;
        private Metronome _metronome;
        private double _startDspTime;
        private readonly List<double> _deltas = new List<double>(Constants.CalibrationTapCount);
        private bool _running;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
            TouchSimulation.Enable();
#endif
            Touch.onFingerDown += OnFingerDown;
        }

        private void OnDisable()
        {
            Touch.onFingerDown -= OnFingerDown;
            StopCalibrationAudio();
            EnhancedTouchSupport.Disable();
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
        }

        private void Start()
        {
            _ui?.SetDoneVisible(false);
            RefreshStoredOffset();
            BeginCalibration();
        }

        /// <summary>Starts or restarts the calibration sequence.</summary>
        public void BeginCalibration()
        {
            StopCalibrationAudio();

            _deltas.Clear();
            _running = true;
            // The metronome schedules the click track, so only compute the start time here.
            _startDspTime = AudioSettings.dspTime + 0.5;
            _songClock = new SongClock(_startDspTime, 0.0);
            _metronome = new Metronome(_audioSource, _tickClip, _bpm, _startDspTime);
            _metronome.BeatStarted += OnBeatStarted;

            _ui?.SetInstruction("Tap in time with the clicks.");
            _ui?.SetAverage(null);
            _ui?.SetLastDelta(null);
            _ui?.SetDoneVisible(false);
        }

        /// <summary>Restarts calibration when the user presses Retry.</summary>
        public void Retry() => BeginCalibration();

        /// <summary>Called when the user finishes calibration.</summary>
        public void Done()
        {
            Debug.Log($"Calibration complete. Stored inputOffsetSec = {CalibrationStore.Load()}");
            TransitionManager.LoadScene("ChartSelectScene");
        }

        /// <summary>
        /// Nudges the stored input offset by <paramref name="deltaSec"/> without
        /// requiring a full re-tap. Useful for fine-tuning by ear.
        /// </summary>
        public void NudgeOffset(double deltaSec)
        {
            double current = CalibrationStore.Load();
            CalibrationStore.Save(current + deltaSec);
            RefreshStoredOffset();
        }

        private void RefreshStoredOffset()
        {
            _ui?.SetStoredOffset(CalibrationStore.Load());
        }

        private void Update()
        {
            if (!_running)
                return;

            _songClock.Tick(Time.unscaledTimeAsDouble);
            _metronome.Update();
        }

        private void OnBeatStarted(int beat)
        {
            _beatMarker?.Pulse();
        }

        private void OnFingerDown(Finger finger)
        {
            double tapDsp = AudioSettings.dspTime;
            if (!ButtonTouch.IsOnButton(finger.screenPosition))
                RecordTap(tapDsp);
        }

        private void RecordTap(double tapDsp)
        {
            if (!_running || _deltas.Count >= Constants.CalibrationTapCount)
                return;

            double secondsPerBeat = 60.0 / _bpm;
            double elapsed = tapDsp - _startDspTime;
            int nearestBeat = (int)Math.Round(elapsed / secondsPerBeat);
            // There is no click to tap to before the first beat.
            if (nearestBeat < 0)
                return;

            double expectedDsp = _startDspTime + nearestBeat * secondsPerBeat;
            double delta = tapDsp - expectedDsp;

            _deltas.Add(delta);
            _ui?.SetLastDelta(delta);
            Debug.Log($"Calibration tap #{_deltas.Count}: delta = {delta * 1000.0:F1} ms");

            if (_deltas.Count >= Constants.CalibrationTapCount)
            {
                _running = false;
                FinishCalibration();
            }
        }

        private void FinishCalibration()
        {
            StopCalibrationAudio();

            double sum = 0.0;
            foreach (double d in _deltas)
                sum += d;

            double average = sum / _deltas.Count;
            CalibrationStore.Save(average);
            RefreshStoredOffset();

            _ui?.SetAverage(average);
            _ui?.SetInstruction("Calibration complete");
            _ui?.SetDoneVisible(true);

            Debug.Log($"Calibration finished. Average delta: {average:F4} s");
        }

        private void StopCalibrationAudio()
        {
            if (_metronome != null)
            {
                _metronome.Stop();
                _metronome.BeatStarted -= OnBeatStarted;
                _metronome = null;
            }
        }
    }
}

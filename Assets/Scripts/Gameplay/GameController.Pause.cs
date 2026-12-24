using System;
using System.Collections.Generic;
using ReflecBeatSimulator.Audio;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Pause, count-in, and continue. Only the audio clock decides when the song continues.</summary>
    public sealed partial class GameController
    {
        private enum PlayState
        {
            Playing,
            Paused,
            CountIn
        }

        [SerializeField] private PauseUI _pauseUI;

        /// <summary>Long notes that lost their finger during the pause. The player can hold them again in the count-in.</summary>
        private readonly List<(NoteObject noteObject, Note note, Judgment headGrade)> _waitingHolds =
            new List<(NoteObject, Note, Judgment)>();

        private PlayState _playState = PlayState.Playing;
        private ResumePlan _resumePlan;
        private double _playedSec;
        private double _clipStartSec;

        /// <summary>Android calls this when the player opens another app.</summary>
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
                Pause();
        }

        /// <summary>Stops the music and the notes, and shows the menu.</summary>
        public void Pause()
        {
            if (!_started || _finished || _playState == PlayState.Paused)
                return;

            // A pause during the count-in keeps the point of the first pause.
            if (_playState == PlayState.Playing)
                _playedSec = AudioSettings.dspTime - _startDspTime;

            _playState = PlayState.Paused;
            _audioSource.Stop();
            _pauseUI?.ShowMenu(_chart.Meta?.Title);
        }

        /// <summary>Starts the count-in. The music is scheduled now, for the moment when the count-in ends.</summary>
        public void Resume()
        {
            if (_playState != PlayState.Paused)
                return;

            _resumePlan = new ResumePlan(AudioSettings.dspTime, Constants.CountInSec, _playedSec, _clipStartSec, _audioClip.length);
            _startDspTime = _resumePlan.SongStartDspTime;
            if (_resumePlan.HasAudio)
                AudioPlayback.ScheduleAt(_audioSource, _audioClip, _resumePlan.AudioDspTime, _resumePlan.ClipPositionSec);

            _playState = PlayState.CountIn;
            UpdateCountIn();
        }

        /// <summary>Returns true while the notes must stay where they are.</summary>
        private bool UpdateCountIn()
        {
            if (_playState != PlayState.CountIn)
                return _playState == PlayState.Paused;

            double left = _resumePlan.ContinueDspTime - AudioSettings.dspTime;
            if (left > 0.0)
            {
                _pauseUI?.ShowCountIn((int)Math.Ceiling(left));
                return true;
            }

            _playState = PlayState.Playing;
            _songClock = new SongClock(_startDspTime, _audioOffsetSec);
            _pauseUI?.ShowPlaying();

            foreach (var held in _waitingHolds)
            {
                _heldLongNotesByNote.Remove(held.note);
                ApplyJudgment(held.note, Judgment.Miss);
            }

            _waitingHolds.Clear();
            return false;
        }

        /// <summary>Returns true if the pause uses this touch, or if it is too early to hit a note.</summary>
        private bool TakeTouchDuringPause(TouchData touch, float playfieldX, TouchLayer layer)
        {
            if (_playState != PlayState.CountIn)
                return _playState == PlayState.Paused;

            for (int i = 0; i < _waitingHolds.Count; i++)
            {
                var held = _waitingHolds[i];
                if (!Judge.CanHold(held.note, playfieldX, layer))
                    continue;

                _waitingHolds.RemoveAt(i);
                _heldLongNotes[touch.TouchId] = held;
                return true;
            }

            // A tap can be a little early for the first note after the count-in, as in the rest of the song.
            return touch.DspTime < _resumePlan.ContinueDspTime - Constants.GoodWindow;
        }

        /// <summary>A finger went up during the pause. The song stands still, so this is not a release at the wrong time.</summary>
        private void ReleaseDuringPause(TouchData touch)
        {
            if (!_heldLongNotes.TryGetValue(touch.TouchId, out var held))
                return;

            _heldLongNotes.Remove(touch.TouchId);

            // The pause was at the end of the note, so the note is complete.
            Judgment release = Judge.JudgeRelease(_playedSec - _audioOffsetSec - _inputOffsetSec, held.note);
            if (release != Judgment.Miss)
            {
                _heldLongNotesByNote.Remove(held.note);
                ApplyJudgment(held.note, Judge.Worse(held.headGrade, release));
                return;
            }

            _waitingHolds.Add(held);
        }
    }
}

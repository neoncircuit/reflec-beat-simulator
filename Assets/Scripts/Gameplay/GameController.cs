using System;
using System.Collections.Generic;
using System.Linq;
using ReflecBeatSimulator.Audio;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Drives the gameplay loop: spawn notes, judge touches, track score, finish.</summary>
    public sealed partial class GameController : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _audioClip;

        [Header("Playfield")]
        [SerializeField] private PlayfieldRenderer _playfield;
        [SerializeField] private TouchInput _touchInput;
        [SerializeField] private GameObject _tapNotePrefab;
        [SerializeField] private GameObject _longNotePrefab;
        [SerializeField] private GameObject _verticalNotePrefab;
        [SerializeField] private GameObject _topNotePrefab;
        [SerializeField] private GameObject _bigBangNotePrefab;

        [Header("UI")]
        [SerializeField] private GameplayUI _gameplayUI;
        [SerializeField] private ResultsUI _resultsUI;
        [SerializeField] private DuelUI _duelUI;

        [Header("Visual Effects")]
        [SerializeField] private HitFeedbackEffect _hitFeedback;

        [Header("Timing")]
        [SerializeField] private double _approachTime = Constants.DefaultApproachTime;
        [SerializeField] private double _scheduleDelay = 0.5;

        private Chart _chart;
        private SongClock _songClock;
        private Score _score;
        private double _startDspTime;
        private double _audioOffsetSec;
        private double _inputOffsetSec;
        private bool _autoplay;
        private bool _syncCheck;
        private SyncReport _syncReport;
        private NoteObjectPool _notePool;

        private List<Note> _sessionNotes;
        private Dictionary<Note, NotePath> _paths;
        private Dictionary<Note, Note> _links;
        private bool _isDuel;
        private double _lastRivalTimeSec;
        private DuelState _duelState;
        private ReflectShot _reflectShot;
        private float _lastHitX = 0.5f;
        private CpuRival _cpuRival;

        /// <summary>Opacity of a Just Reflect shot when the rival is dim.</summary>
        private const float DimShotOpacity = 0.5f;

        private readonly List<NoteObject> _activeNotes = new List<NoteObject>();
        private readonly HashSet<Note> _judgedNotes = new HashSet<Note>();
        private readonly HashSet<Note> _spawnedNotes = new HashSet<Note>();

        private readonly Dictionary<int, (NoteObject noteObject, Note note, Judgment headGrade)> _heldLongNotes =
            new Dictionary<int, (NoteObject, Note, Judgment)>();

        private readonly HashSet<Note> _heldLongNotesByNote = new HashSet<Note>();
        private readonly HashSet<Note> _autoplayDownSent = new HashSet<Note>();
        private readonly Dictionary<Note, int> _autoplayLongTouchIds = new Dictionary<Note, int>();
        private int _nextSyntheticTouchId = -1;

        private bool _started;
        private bool _finished;

        private void Start()
        {
            if (_audioSource == null)
            {
                Debug.LogError("GameController: AudioSource is not assigned.");
                enabled = false;
                return;
            }

            _chart = ChartSession.HasChart ? ChartSession.Chart : BuildDemoChart();
            if (ChartSession.AudioClip != null)
                _audioClip = ChartSession.AudioClip;

            if (_audioClip == null)
            {
                Debug.LogError("GameController: No audio clip assigned or selected in ChartSession.");
                enabled = false;
                return;
            }

            _autoplay = ChartSession.UsesAutoplay;
            _syncCheck = ChartSession.SyncCheck;
            if (_syncCheck)
            {
                AudioSettings.GetDSPBufferSize(out int bufferLength, out _);
                _syncReport = new SyncReport(1000.0 * bufferLength / AudioSettings.outputSampleRate);
            }

            new TimingConverter(_chart.Timing).ApplyTimes(_chart.Notes);
            _sessionNotes = _chart.Notes;

            _approachTime = ChartSession.IsPreview
                ? Constants.DefaultApproachTime
                : ChartSession.ApproachTime;
            if (_approachTime <= 0.0)
                _approachTime = Constants.DefaultApproachTime;

            // A preview uses the paths of the full chart, so that a section looks the same in it.
            _paths = ChartSession.StraightNotes
                ? NotePathPlanner.PlanStraight(_chart.Notes)
                : NotePathPlanner.Plan(_chart.Notes, _approachTime);

            double chartOffsetSec = _chart.Timing.AudioOffsetMs / 1000.0;

            if (ChartSession.IsPreview)
            {
                double previewStartAudio = ChartSession.PreviewStartSec;
                double previewEndAudio = ChartSession.PreviewEndSec;
                double previewStartChart = previewStartAudio - chartOffsetSec;
                double previewEndChart = previewEndAudio - chartOffsetSec;
                if (previewStartChart >= previewEndChart)
                {
                    Debug.LogError($"GameController: Invalid preview range [{previewStartAudio}, {previewEndAudio}) with offset {chartOffsetSec}.");
                    enabled = false;
                    return;
                }

                _sessionNotes = ChartSection.GetNotesInRange(_chart.Notes, previewStartChart, previewEndChart);

                _audioOffsetSec = chartOffsetSec - previewStartAudio;
                _clipStartSec = previewStartAudio;
                _startDspTime = AudioPlayback.Schedule(_audioSource, _audioClip, _scheduleDelay, previewStartAudio);
            }
            else
            {
                _audioOffsetSec = chartOffsetSec;
                _startDspTime = AudioPlayback.Schedule(_audioSource, _audioClip, _scheduleDelay);
            }

            // Only the notes of this session, so that a line in a preview does not go to a note that never comes.
            _links = NoteLinks.Find(_sessionNotes);
            _isDuel = !ChartSession.IsPreview && HasRivalNotes(_sessionNotes);
            if (_playfield != null && HasRivalNotes(_sessionNotes) && ChartSession.RivalView != RivalView.Hide)
                _playfield.ShowRivalSide(ChartSession.RivalView == RivalView.Dim);

            _lastRivalTimeSec = _sessionNotes.Where(n => n.IsRival).Select(n => n.TimeSec).DefaultIfEmpty(double.MinValue).Max();
            int scoreableNotes = HasRivalNotes(_sessionNotes)
                ? CountPlayerNotes(_sessionNotes)
                : _sessionNotes.Count;
            _score = new Score(scoreableNotes);

            // During autoplay, a hand on the screen must not change the result.
            if (_touchInput != null && !_autoplay)
            {
                _touchInput.OnTouchBegan += HandleTouchBegan;
                _touchInput.OnTouchEnded += HandleTouchEnded;
            }

            if (_isDuel)
            {
                RivalConfig rivalConfig = _chart.Rival ?? RivalConfig.Default;
                _duelState = new DuelState(rivalConfig);
                _cpuRival = new CpuRival(_sessionNotes, rivalConfig);
                _duelUI?.Initialize(
                    _duelState.PlayerHp, _duelState.MaxPlayerHp,
                    _duelState.RivalHp, _duelState.MaxRivalHp);
                if (_duelUI != null)
                    _duelUI.OnReflectRequested += ActivateJustReflect;
            }
            else
            {
                _duelUI?.gameObject.SetActive(false);
            }

            if (_pauseUI != null)
            {
                _pauseUI.OnPauseRequested += Pause;
                _pauseUI.OnResumeRequested += Resume;
            }

            _inputOffsetSec = CalibrationStore.Load();

            var prefabsByType = new Dictionary<string, GameObject>
            {
                { NoteType.Tap, _tapNotePrefab },
                { NoteType.Long, _longNotePrefab },
                { NoteType.Vertical, _verticalNotePrefab },
                { NoteType.Top, _topNotePrefab },
                { NoteType.BigBang, _bigBangNotePrefab }
            };
            _notePool = new NoteObjectPool(prefabsByType, transform);

            _songClock = new SongClock(_startDspTime, _audioOffsetSec);
            _started = true;
        }

        private void OnDestroy()
        {
            if (_touchInput != null)
            {
                _touchInput.OnTouchBegan -= HandleTouchBegan;
                _touchInput.OnTouchEnded -= HandleTouchEnded;
            }

            _notePool?.Clear();
        }

        private void Update()
        {
            if (!_started || _finished)
                return;

            if (UpdateCountIn())
                return;

            double songTime = _songClock.Tick(Time.unscaledTimeAsDouble);
            // Slow frames while the scene loads are before the music, so they do not count.
            if (_syncReport != null && AudioSettings.dspTime >= _startDspTime)
                _syncReport.RecordClockDriftMs(Math.Abs(_songClock.LastDrift) * 1000.0);

            SpawnNotes(songTime);
            UpdateNotePositions(songTime);

            if (_autoplay)
                ProcessAutoplay(songTime);

            if (_isDuel)
            {
                ProcessCpuRival(songTime);
                UpdateReflectShot(songTime);
            }

            if (_playfield != null)
            {
                _playfield.UpdateWallSparks(songTime);
                _playfield.UpdateHitBursts(songTime);
            }

            if (!_isDuel)
                RemoveRivalNotesAtTheirTarget(songTime);

            CheckMisses(songTime);
            CheckFinish(songTime);
        }

        private void SpawnNotes(double songTime)
        {
            foreach (var note in _sessionNotes)
            {
                if (_spawnedNotes.Contains(note))
                    continue;

                if (note.TimeSec - songTime <= _approachTime)
                {
                    _spawnedNotes.Add(note);
                    SpawnNote(note);
                }
            }
        }

        private void SpawnNote(Note note)
        {
            if (_playfield == null)
                return;

            if (ChartSession.RivalView == RivalView.Hide && note.IsRival)
                return;

            if (_notePool == null)
            {
                Debug.LogError("GameController: NoteObjectPool is not initialized.");
                return;
            }

            NotePath path = _paths.TryGetValue(note, out NotePath planned)
                ? planned
                : NotePath.Straight(NotePathPlanner.TargetX(note));
            Vector3 spawnPos = note.Type == NoteType.Top
                ? _playfield.GetTopSpawnPosition(note.Zone)
                : _playfield.GetSpawnPosition(path.StartX);

            NoteObject noteObject = _notePool.Get(note.Type, spawnPos);
            if (noteObject == null)
            {
                Debug.LogError($"GameController: NoteObjectPool failed to provide a note for type '{note.Type}'.");
                return;
            }

            noteObject.Initialize(note, _playfield, _approachTime, path, _notePool);
            if (_links.TryGetValue(note, out Note next))
                noteObject.SetLink(next, _paths[next]);
            _activeNotes.Add(noteObject);
        }

        private void UpdateNotePositions(double songTime)
        {
            for (int i = _activeNotes.Count - 1; i >= 0; i--)
            {
                var noteObject = _activeNotes[i];
                if (noteObject == null || !noteObject.gameObject.activeInHierarchy)
                {
                    _activeNotes.RemoveAt(i);
                    continue;
                }

                noteObject.UpdatePosition(songTime, _inputOffsetSec);
            }
        }

        private void HandleTouchBegan(TouchData touch)
        {
            if (!_started || _finished)
                return;

            if (touch.IsScreenSpace && ButtonTouch.IsOnButton(touch.ScreenPosition))
                return;

            double adjustedTouchTime = ToSongTime(touch.DspTime);
            float playfieldX = ResolvePlayfieldX(touch);
            TouchLayer layer = ResolveLayer(touch);
            if (TakeTouchDuringPause(touch, playfieldX, layer))
                return;

            var candidates = CollectUnjudgedCandidates();
            var result = Judge.JudgeTouch(adjustedTouchTime, playfieldX, candidates, layer);

            if (!result.HasValue)
                return;

            var (note, grade) = result.Value;
            if (note.Type == NoteType.Long)
            {
                NoteObject noteObject = FindActiveNoteObject(note);
                if (noteObject == null)
                    return;

                noteObject.MarkHeld();
                _heldLongNotes[touch.TouchId] = (noteObject, note, grade);
                _heldLongNotesByNote.Add(note);
            }
            else
            {
                ApplyJudgment(note, grade);
            }
        }

        private void HandleTouchEnded(TouchData touch)
        {
            if (!_started || _finished)
                return;

            if (_playState != PlayState.Playing)
            {
                ReleaseDuringPause(touch);
                return;
            }

            if (!_heldLongNotes.TryGetValue(touch.TouchId, out var held))
                return;

            _heldLongNotes.Remove(touch.TouchId);
            _heldLongNotesByNote.Remove(held.note);

            if (held.noteObject == null)
                return;

            double adjustedReleaseTime = ToSongTime(touch.DspTime);
            Judgment releaseGrade = Judge.JudgeRelease(adjustedReleaseTime, held.note);
            Judgment finalGrade = Judge.Worse(held.headGrade, releaseGrade);
            ApplyJudgment(held.note, finalGrade);
        }

        private float ResolvePlayfieldX(TouchData touch)
        {
            if (!touch.IsScreenSpace)
                return touch.NormalizedX;

            if (_playfield != null)
                return _playfield.ScreenToNormalizedX(touch.ScreenPosition, Camera.main);

            return touch.NormalizedX;
        }

        private TouchLayer ResolveLayer(TouchData touch)
        {
            return touch.IsScreenSpace && _playfield != null
                ? _playfield.ScreenToLayer(touch.ScreenPosition, Camera.main)
                : touch.Layer;
        }

        private IEnumerable<Note> CollectUnjudgedCandidates()
        {
            foreach (var noteObject in _activeNotes)
            {
                if (noteObject == null || noteObject.IsJudged)
                    continue;

                Note note = noteObject.Note;
                if (note.IsRival)
                    continue;

                // A held note already has its touch. It must not take the touch of a note near it.
                if (!_judgedNotes.Contains(note) && !_heldLongNotesByNote.Contains(note))
                    yield return note;
            }
        }

        private NoteObject FindActiveNoteObject(Note note)
        {
            foreach (var noteObject in _activeNotes)
            {
                if (noteObject != null && noteObject.Note == note)
                    return noteObject;
            }

            return null;
        }

        private void ProcessAutoplay(double songTime)
        {
            foreach (var noteObject in _activeNotes)
            {
                if (noteObject == null || noteObject.IsJudged)
                    continue;

                Note note = noteObject.Note;
                if (note.IsRival)
                    continue;

                if (_autoplayDownSent.Contains(note))
                {
                    if (note.Type == NoteType.Long &&
                        _autoplayLongTouchIds.TryGetValue(note, out int touchId))
                    {
                        if (songTime >= note.EndTimeSec)
                        {
                            double releaseDsp = ToDspTime(note.EndTimeSec);
                            HandleTouchEnded(new TouchData(touchId, NotePathPlanner.TargetX(note), releaseDsp));
                            _autoplayLongTouchIds.Remove(note);
                        }
                    }

                    continue;
                }

                if (songTime < note.TimeSec)
                    continue;

                int syntheticTouchId = _nextSyntheticTouchId--;
                double dsp = ToDspTime(note.TimeSec);
                // The song time follows the audio clock without its steps. The clock drift shows the difference.
                _syncReport?.RecordTimingDeltaMs((songTime - note.TimeSec) * 1000.0);

                TouchLayer layer = note.Type == NoteType.Top ? TouchLayer.Circles : TouchLayer.Line;
                HandleTouchBegan(new TouchData(syntheticTouchId, NotePathPlanner.TargetX(note), dsp, layer));
                _autoplayDownSent.Add(note);

                if (note.Type == NoteType.Long)
                    _autoplayLongTouchIds[note] = syntheticTouchId;
            }
        }

        private void CheckMisses(double songTime)
        {
            // A player taps later than the raw song time by the input offset. The game must wait as long.
            double touchTime = songTime - _inputOffsetSec;
            for (int i = _activeNotes.Count - 1; i >= 0; i--)
            {
                var noteObject = _activeNotes[i];
                if (noteObject == null || noteObject.IsJudged)
                    continue;

                Note note = noteObject.Note;
                if (note.IsRival)
                    continue;

                if (note.Type == NoteType.Long)
                {
                    if (_heldLongNotesByNote.Contains(note))
                    {
                        if (Judge.IsTooLate(touchTime, note.EndTimeSec))
                        {
                            ForceLongNoteMiss(note);
                            _activeNotes.RemoveAt(i);
                        }
                        continue;
                    }

                    if (Judge.IsTooLate(touchTime, note.EndTimeSec))
                    {
                        ApplyJudgment(note, Judgment.Miss);
                        _activeNotes.RemoveAt(i);
                    }
                }
                else
                {
                    if (Judge.IsTooLate(touchTime, note.TimeSec))
                    {
                        ApplyJudgment(note, Judgment.Miss);
                        _activeNotes.RemoveAt(i);
                    }
                }
            }
        }

        private void ApplyJudgment(Note note, Judgment grade)
        {
            if (!_judgedNotes.Add(note))
                return;

            if (!note.IsRival && grade != Judgment.Miss)
                _lastHitX = NotePathPlanner.TargetX(note);

            _syncReport?.RecordJudged();
            if (grade == Judgment.Miss)
                _syncReport?.RecordMiss();

            _score.Apply(grade);
            if (_isDuel && !note.IsRival)
                _duelState.OnPlayerJudgment(note, grade);

            _gameplayUI?.SetScore(_score);

            Vector3? judgmentWorldPos = null;

            if (_playfield != null)
            {
                if (note.Type == NoteType.Top)
                {
                    Vector3 pos = _playfield.GetTopWorldPosition(note.Zone);
                    pos.y += Constants.JudgmentTextWorldOffsetY;
                    judgmentWorldPos = pos;

                    _playfield.FlashTopCircle(note.Zone, grade);
                    PlayHitEffect(_playfield.GetTopWorldPosition(note.Zone), grade);
                }
                else
                {
                    float visualX = NotePathPlanner.TargetX(note);
                    Vector3 pos = _playfield.GetWorldPosition(visualX);
                    pos.y += Constants.JudgmentTextWorldOffsetY;
                    judgmentWorldPos = pos;

                    _playfield.FlashJudgmentLine(grade);
                    Vector3 feedbackPos = _playfield.GetWorldPosition(visualX);
                    feedbackPos.z = -0.1f;
                    PlayHitEffect(feedbackPos, grade);
                }
            }

            _gameplayUI?.ShowJudgment(grade, judgmentWorldPos);

            SyncDuelUI();

            foreach (var noteObject in _activeNotes)
            {
                if (noteObject != null && noteObject.Note == note)
                {
                    noteObject.MarkJudged();
                    break;
                }
            }
        }

        /// <summary>A miss shows only a small ring, so that it does not look like a reward.</summary>
        private void PlayHitEffect(Vector3 position, Judgment grade)
        {
            if (grade != Judgment.Miss)
                _playfield.PlayHitBurst(position, ColorForGrade(grade), grade);
            else if (_hitFeedback != null)
                _hitFeedback.Play(position, ColorForGrade(grade));
        }

        private void ForceLongNoteMiss(Note note)
        {
            int? touchIdToRemove = null;
            foreach (var pair in _heldLongNotes)
            {
                if (pair.Value.note == note)
                {
                    touchIdToRemove = pair.Key;
                    break;
                }
            }

            if (touchIdToRemove.HasValue)
            {
                _heldLongNotes.Remove(touchIdToRemove.Value);
                _heldLongNotesByNote.Remove(note);
            }

            ApplyJudgment(note, Judgment.Miss);
        }

        private void CheckFinish(double songTime)
        {
            int judgedTarget = _isDuel
                ? _sessionNotes.Count
                : CountPlayerNotes(_sessionNotes);
            // Nobody judges rival notes in a preview, so wait until they have passed.
            bool allJudged = _judgedNotes.Count >= judgedTarget && (_isDuel || songTime >= _lastRivalTimeSec);

            if (_isDuel)
            {
                if (!_duelState.IsFinished && !allJudged)
                    return;

                _finished = true;
                StopVisualEffects();
                _pauseUI?.gameObject.SetActive(false);
                DuelOutcome outcome = _duelState.ResolveOutcome();

                if (_audioSource != null)
                    _audioSource.Stop();

                if (_gameplayUI != null)
                    _gameplayUI.gameObject.SetActive(false);

                _duelUI?.gameObject.SetActive(false);

                foreach (var noteObject in _activeNotes)
                {
                    if (noteObject != null)
                        noteObject.ReturnToPool();
                }
                _activeNotes.Clear();
                _notePool?.Clear();

                SaveHighScore();
                _resultsUI?.Show(_score, outcome, _syncReport);
                return;
            }

            if (!allJudged)
                return;

            _finished = true;
            StopVisualEffects();
            _pauseUI?.gameObject.SetActive(false);
            if (_audioSource != null)
                _audioSource.Stop();

            if (_gameplayUI != null)
                _gameplayUI.gameObject.SetActive(false);

            foreach (var noteObject in _activeNotes)
            {
                if (noteObject != null)
                    noteObject.ReturnToPool();
            }
            _activeNotes.Clear();
            _notePool?.Clear();

            SaveHighScore();
            _resultsUI?.Show(_score, null, _syncReport);
        }

        private void SaveHighScore()
        {
            if (ChartSession.IsPreview || _autoplay)
                return;

            HighScoreStore.SaveIfBetter(ChartSession.ChartPath, _score);
        }

        private double ToSongTime(double dspTime)
        {
            return dspTime - _startDspTime - _audioOffsetSec - _inputOffsetSec;
        }

        private double ToDspTime(double songTime)
        {
            return _startDspTime + songTime + _audioOffsetSec + _inputOffsetSec;
        }

        private void ProcessCpuRival(double songTime)
        {
            if (!_isDuel || _duelState == null || _duelState.IsFinished)
                return;

            _cpuRival?.Process(songTime, OnCpuJudgment);
            SyncDuelUI();
        }

        /// <summary>Nobody plays the rival notes in a preview, so they must not stay on the rival's line.</summary>
        private void RemoveRivalNotesAtTheirTarget(double songTime)
        {
            foreach (NoteObject noteObject in _activeNotes)
            {
                if (noteObject == null || noteObject.IsJudged || !noteObject.Note.IsRival || songTime < noteObject.Note.TimeSec)
                    continue;

                noteObject.MarkJudged();
                if (_playfield != null)
                    _playfield.FlashRivalHit(noteObject.Note);
            }
        }

        private void OnCpuJudgment(Note note, Judgment grade)
        {
            if (!_judgedNotes.Add(note))
                return;

            _duelState?.OnCpuJudgment(note, grade);
            if (_playfield != null)
                _playfield.FlashRivalHit(note);

            foreach (var noteObject in _activeNotes)
            {
                if (noteObject != null && noteObject.Note == note)
                {
                    noteObject.MarkJudged();
                    break;
                }
            }

            SyncDuelUI();
        }

        private void ActivateJustReflect()
        {
            if (!_isDuel || _duelState == null || _playState != PlayState.Playing)
                return;

            if (_duelState.ActivateJustReflect())
            {
                double songTime = _songClock.Tick(Time.unscaledTimeAsDouble);
                if (!_duelState.IsFinished)
                    LaunchReflectShot(songTime);

                SyncDuelUI();
                if (_duelState.IsFinished)
                    CheckFinish(songTime);
            }
        }

        private void LaunchReflectShot(double songTime)
        {
            // The rival has no line to hit if the player hides it.
            if (_playfield == null || !_playfield.HasRivalSide || _tapNotePrefab == null)
                return;

            if (_reflectShot == null)
            {
                NoteObject note = _tapNotePrefab.GetComponent<NoteObject>();
                _reflectShot = ReflectShot.Create(_playfield, note.TrailSprite, note.TrailMaterial);
            }

            _reflectShot.Launch(_lastHitX, songTime, _playfield.RivalOpacity < 1f ? DimShotOpacity : 1f);
        }

        private void StopVisualEffects()
        {
            if (_reflectShot != null)
                _reflectShot.Stop();
            if (_playfield != null)
            {
                _playfield.StopWallSparks();
                _playfield.StopHitBursts();
            }
        }

        private void UpdateReflectShot(double songTime)
        {
            if (_reflectShot == null || !_reflectShot.UpdatePosition(songTime))
                return;

            _playfield.FlashRivalLine(DefaultVisualTheme.Accent);
            SyncDuelUI();
        }

        /// <summary>
        /// Returns the rival HP to show. The damage of a shot counts at once, but the bar goes down when the shot lands.
        /// </summary>
        private int ShownRivalHp()
        {
            bool isWaiting = _reflectShot != null && _reflectShot.IsInFlight && !_duelState.IsFinished;
            return isWaiting ? Math.Min(_duelState.MaxRivalHp, _duelState.RivalHp + Constants.ReflectDamage) : _duelState.RivalHp;
        }

        private void SyncDuelUI()
        {
            if (_duelUI == null || _duelState == null)
                return;

            _duelUI.SetPlayerHp(_duelState.PlayerHp, _duelState.MaxPlayerHp);
            _duelUI.SetRivalHp(ShownRivalHp(), _duelState.MaxRivalHp);
            _duelUI.SetGauge(_duelState.Gauge, Constants.MaxGauge);
        }

        private static bool HasRivalNotes(List<Note> notes)
        {
            return notes.Any(n => n.IsRival);
        }

        private static Color ColorForGrade(Judgment grade)
        {
            return DefaultVisualTheme.ColorForGrade(grade);
        }

        private static int CountPlayerNotes(List<Note> notes)
        {
            return notes.Count(n => !n.IsRival);
        }

        private static Chart BuildDemoChart()
        {
            var chart = new Chart
            {
                Meta = new ChartMeta
                {
                    Title = "M1 Demo",
                    Artist = "Original",
                    Charter = "simulator",
                    AudioFile = "PlaceholderBeat.wav",
                    Difficulty = "EASY",
                    Level = 1
                },
                Timing = new ChartTiming
                {
                    Ppq = Constants.Ppq,
                    AudioOffsetMs = 0,
                    BpmChanges = new List<BpmChange>
                    {
                        new BpmChange { Tick = 0, Bpm = 120 }
                    }
                }
            };

            const int LeadInBeats = 2;
            const float DemoStepX = 1f / 6f;
            for (int i = 0; i < 12; i++)
            {
                float x = 0.25f + (i % 4) * DemoStepX;
                chart.Notes.Add(new Note
                {
                    Tick = (i + LeadInBeats) * Constants.Ppq,
                    Type = NoteType.Tap,
                    X = x
                });
            }

            return chart;
        }
    }
}

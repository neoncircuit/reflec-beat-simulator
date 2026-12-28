#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>
    /// Editor window for authoring charts: create chart folders, list existing charts, show the
    /// places that <see cref="ChartCheck"/> finds, and preview a time range of a chart in the gameplay scene.
    /// Sync Check records the section in a <see cref="SyncReport"/> and shows
    /// WITHIN TARGET or OUTSIDE TARGET on the results panel. It measures frame and clock
    /// timing only. It cannot detect a wrong chart offset or a wrong tick.
    /// </summary>
    public class ChartPreviewWindow : EditorWindow
    {
        private const string GameplayScenePath = "Assets/Scenes/GameplayScene.unity";
        private const string NewChartNameKey = "ReflecBeatSimulator.NewChartName";
        private const string NewAudioPathKey = "ReflecBeatSimulator.NewAudioPath";

        /// <summary>A preview of a problem starts this long before it, in seconds.</summary>
        private const float ProblemLeadSec = 2f;

        private List<ChartReport> _reports = new List<ChartReport>();
        private Vector2 _scrollPosition;
        private Vector2 _problemScrollPosition;
        private string _selectedDirectory;

        private float _startTime;
        private float _duration = 10f;
        private bool _autoplay = true;
        private bool _syncCheck = true;

        private string _newChartName = "";
        private string _newAudioPath = "";
        private string _statusMessage = "";

        private static EnterPlayModeOptions s_savedEnterPlayModeOptions;
        private static bool s_savedEnterPlayModeOptionsEnabled;
        private static bool s_restoringPlayModeOptions;

        [MenuItem("Reflec Beat/Chart Preview")]
        public static void ShowWindow()
        {
            GetWindow<ChartPreviewWindow>("Chart Preview");
        }

        private void OnEnable()
        {
            _newChartName = SessionState.GetString(NewChartNameKey, "");
            _newAudioPath = SessionState.GetString(NewAudioPathKey, "");
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            SessionState.SetString(NewChartNameKey, _newChartName);
            SessionState.SetString(NewAudioPathKey, _newAudioPath);
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        /// <summary>Reads the charts again when the author comes back from the text editor.</summary>
        private void OnFocus()
        {
            Refresh();
        }

        private void OnGUI()
        {
            GUILayout.Label("Chart Preview", EditorStyles.boldLabel);

            DrawChartList();
            DrawCheck();
            DrawPreviewControls();
            DrawExport();
            DrawNewChartSection();
            DrawStatus();
        }

        private void DrawChartList()
        {
            GUILayout.Label("Charts", EditorStyles.boldLabel);

            if (_reports.Count == 0)
            {
                EditorGUILayout.HelpBox("No charts found. Create one below or add chart folders to your persistentDataPath/charts/ directory.", MessageType.Info);
                return;
            }

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, GUILayout.ExpandHeight(true));
            foreach (ChartReport report in _reports)
            {
                bool selected = report.Directory == _selectedDirectory;
                bool newSelected = GUILayout.Toggle(selected, report.Label, EditorStyles.radioButton);
                if (newSelected && !selected)
                    _selectedDirectory = report.Directory;
            }
            GUILayout.EndScrollView();
        }

        /// <summary>Shows how busy the selected chart is, and the places that need a look.</summary>
        private void DrawCheck()
        {
            ChartReport report = Selected;
            if (report == null)
                return;

            GUILayout.Label("Check", EditorStyles.boldLabel);
            if (report.Error != null)
            {
                EditorGUILayout.HelpBox($"The game cannot read this chart. {report.Error}", MessageType.Error);
                return;
            }

            ChartStats stats = report.Stats;
            EditorGUILayout.LabelField(
                $"{stats.PlayerNotes} player notes, {stats.RivalNotes} rival notes. " +
                $"{stats.NotesPerSec:0.0} player notes a second, {stats.BusiestNotesPerSec:0.0} in the busiest {ChartStats.BusiestSectionSec:0} seconds.",
                EditorStyles.wordWrappedLabel);

            if (report.Problems.Count == 0)
            {
                EditorGUILayout.HelpBox("No problems found. This check cannot tell if the notes are on the beat, so preview the chart too.", MessageType.Info);
                return;
            }

            string places = report.Problems.Count == 1 ? "1 place" : $"{report.Problems.Count} places";
            EditorGUILayout.HelpBox($"Look at {places}. Click Go To, then Preview Section.", MessageType.Warning);
            _problemScrollPosition = GUILayout.BeginScrollView(_problemScrollPosition, GUILayout.ExpandHeight(true));
            foreach (ChartProblem problem in report.Problems)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Go To", GUILayout.Width(60f)))
                {
                    // A text field that has the focus keeps its old text.
                    GUI.FocusControl(null);
                    _startTime = Mathf.Max(0f, (float)problem.TimeSec - ProblemLeadSec);
                    _duration = Mathf.Max(_duration, 2f * ProblemLeadSec);
                }

                EditorGUILayout.LabelField($"{problem.TimeSec:0.00} s, tick {problem.Tick}: {problem.Message}", EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        private void DrawPreviewControls()
        {
            GUILayout.Label("Preview Range", EditorStyles.boldLabel);
            _startTime = EditorGUILayout.FloatField("Start Time (sec)", _startTime);
            _duration = EditorGUILayout.FloatField("Duration (sec)", _duration);
            _autoplay = EditorGUILayout.Toggle("Autoplay", _autoplay);

            // Sync Check measures autoplay, so it is off when the user plays.
            using (new EditorGUI.DisabledScope(!_autoplay))
            {
                bool syncCheck = EditorGUILayout.Toggle("Sync Check", _autoplay && _syncCheck);
                if (_autoplay)
                    _syncCheck = syncCheck;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh"))
                Refresh();

            // A scene cannot be opened while the game runs.
            bool canPreview = Selected?.Chart != null && _duration > 0f && !EditorApplication.isPlayingOrWillChangePlaymode;
            using (new EditorGUI.DisabledScope(!canPreview))
            {
                if (GUILayout.Button("Preview Section"))
                    _ = PreviewSelectedAsync();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>Makes one file with all the levels of the selected song, to give to other people.</summary>
        private void DrawExport()
        {
            ChartReport report = Selected;
            using (new EditorGUI.DisabledScope(report?.Chart == null))
            {
                if (!GUILayout.Button("Export Song..."))
                    return;
            }

            string name = System.IO.Path.GetFileName(report.Directory);
            string path = EditorUtility.SaveFilePanel("Export Song", "", name, "zip");
            if (string.IsNullOrEmpty(path))
                return;

            List<string> titles = SongPackExporter.Export(report.Directory, path, out string error);
            _statusMessage = titles != null
                ? $"Exported to {path}: {string.Join(", ", titles)}. Only share music and charts that you have the right to share."
                : $"Not exported: {error}";
        }

        private void DrawNewChartSection()
        {
            GUILayout.Label("New Chart", EditorStyles.boldLabel);
            _newChartName = EditorGUILayout.TextField("Chart Name", _newChartName);

            EditorGUILayout.BeginHorizontal();
            _newAudioPath = EditorGUILayout.TextField("Audio File", _newAudioPath);
            if (GUILayout.Button("Browse...", GUILayout.Width(80f)))
            {
                string path = EditorUtility.OpenFilePanel("Select Audio", "", "wav,mp3,ogg");
                if (!string.IsNullOrEmpty(path))
                    _newAudioPath = path;
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Create Chart"))
            {
                string directory = ChartAuthoringTools.CreateChartFolder(_newChartName, _newAudioPath, out string error);
                if (!string.IsNullOrEmpty(directory))
                {
                    _statusMessage = $"Created chart at {directory}";
                    _newChartName = "";
                    _newAudioPath = "";
                    _selectedDirectory = directory;
                    Refresh();
                }
                else
                {
                    _statusMessage = $"Chart not created: {error}";
                    Debug.LogError($"ChartPreviewWindow: {_statusMessage}");
                }
            }
        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(_statusMessage))
                return;

            EditorGUILayout.HelpBox(_statusMessage, MessageType.Info);
        }

        /// <summary>The report of the selected chart, or <c>null</c> if no chart is selected.</summary>
        private ChartReport Selected => _reports.Find(report => report.Directory == _selectedDirectory);

        private void Refresh()
        {
            _reports = ChartAuthoringTools.DiscoverChartDirectories().Select(ChartReport.Read).ToList();
        }

        private async Task PreviewSelectedAsync()
        {
            string directory = _selectedDirectory;
            double startSec = Math.Max(0.0, _startTime);
            double endSec = startSec + Math.Max(0.1, _duration);

            try
            {
                using var cts = new CancellationTokenSource();
                var (chart, audio) = await ChartLoader.LoadAsync(directory, cts.Token);

                if (audio == null)
                {
                    _statusMessage = "Failed to load audio clip.";
                    return;
                }

                ChartSession.SetPreview(chart, audio, startSec, endSec);
                ChartSession.Autoplay = _autoplay;
                ChartSession.SyncCheck = _autoplay && _syncCheck;

                if (!OpenGameplayScene())
                {
                    _statusMessage = "Preview canceled.";
                    return;
                }

                SaveEnterPlayModeOptions();
                EnterPlayModeWithDomainReloadDisabled();

                _statusMessage = "Entering preview...";
            }
            catch (Exception ex)
            {
                _statusMessage = $"Preview failed: {ex.Message}";
                Debug.LogError($"ChartPreviewWindow: Preview failed for '{directory}': {ex}");
            }
        }

        /// <summary>Opens the gameplay scene. Returns false if the user cancels because a scene has changes.</summary>
        private static bool OpenGameplayScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            EditorSceneManager.OpenScene(GameplayScenePath);
            return true;
        }

        private static void SaveEnterPlayModeOptions()
        {
            s_savedEnterPlayModeOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            s_savedEnterPlayModeOptions = EditorSettings.enterPlayModeOptions;
            s_restoringPlayModeOptions = true;
        }

        private static void EnterPlayModeWithDomainReloadDisabled()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!s_restoringPlayModeOptions)
                return;

            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorSettings.enterPlayModeOptionsEnabled = s_savedEnterPlayModeOptionsEnabled;
                EditorSettings.enterPlayModeOptions = s_savedEnterPlayModeOptions;
                s_restoringPlayModeOptions = false;
            }
        }
    }
}
#endif

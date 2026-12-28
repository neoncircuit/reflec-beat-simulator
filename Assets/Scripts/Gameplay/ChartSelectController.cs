using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Populates the chart-select screen and loads the chosen chart into the gameplay scene.</summary>
    public sealed class ChartSelectController : MonoBehaviour
    {
        [SerializeField] private ChartSelectUI _ui;

        private readonly List<SongListEntry> _songs = new List<SongListEntry>();
        private bool _isLoading;
        private CancellationTokenSource _loadCts;

        private void Start()
        {
            if (_ui != null)
            {
                _ui.OnChartSelected += OnChartSelected;
                _ui.OnCalibrate += OnCalibrate;
            }

            if (ContentBootstrapper.IsComplete)
            {
                RefreshList();
            }
            else if (ContentBootstrapper.HasFailed)
            {
                // The copy can fail before this object starts to listen.
                ShowBootstrapFailure();
            }
            else
            {
                _ui?.SetTitle("Loading charts...");
                _ui?.SetInteractable(false);
                ContentBootstrapper.OnBootstrapComplete += OnBootstrapComplete;
                ContentBootstrapper.OnBootstrapFailed += OnBootstrapFailed;
            }
        }

        private void OnBootstrapComplete()
        {
            ContentBootstrapper.OnBootstrapComplete -= OnBootstrapComplete;
            ContentBootstrapper.OnBootstrapFailed -= OnBootstrapFailed;
            RefreshList();
        }

        private void OnBootstrapFailed()
        {
            ContentBootstrapper.OnBootstrapComplete -= OnBootstrapComplete;
            ContentBootstrapper.OnBootstrapFailed -= OnBootstrapFailed;
            ShowBootstrapFailure();
        }

        /// <summary>Shows the songs that are on the device, although the bundled songs are not complete.</summary>
        private void ShowBootstrapFailure()
        {
            RefreshList();
            _ui?.SetTitle("Some songs are missing");
        }

        private void OnDestroy()
        {
            if (_ui != null)
            {
                _ui.OnChartSelected -= OnChartSelected;
                _ui.OnCalibrate -= OnCalibrate;
            }

            ContentBootstrapper.OnBootstrapComplete -= OnBootstrapComplete;
            ContentBootstrapper.OnBootstrapFailed -= OnBootstrapFailed;

            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = null;
        }

        private void RefreshList()
        {
            List<SongListEntry> songs = SongListEntry.ReadSorted(ChartRepository.DiscoverChartDirectories());
            Debug.Log($"ChartSelectController: found {songs.Count} chart directories.");

            _ui?.SetTitle("Choose a song");
            _ui?.ClearButtons();

            // The index of a card is also the index of its song.
            _songs.Clear();
            foreach (SongListEntry song in songs)
            {
                Debug.Log($"  [{_songs.Count}] {song.Directory}");
                string level = song.Level.HasValue ? $"Level {song.Level}" : string.Empty;
                _ui?.AddButton(song.Title, song.Artist, level, BestText(song), _songs.Count, song.IsAdded);
                _songs.Add(song);
            }

            if (_songs.Count == 0)
                _ui?.AddButton("No charts found", string.Empty, string.Empty, string.Empty, -1);

            _ui?.SetInteractable(true);
        }

        /// <summary>Reads the list again after the player added songs, and selects one of them.</summary>
        /// <param name="directory">Full path of the chart folder to select.</param>
        public void ShowNewSong(string directory)
        {
            RefreshList();
            if (_ui != null)
                _ui.SelectAndShow(_songs.FindIndex(song => song.Directory == directory));
        }

        /// <summary>Returns the song of a card.</summary>
        public SongListEntry GetSong(int index) => _songs[index];

        /// <summary>Reads the list again after the player removed a song, and selects the song that is now in its place.</summary>
        /// <param name="index">Index of the card that the song had.</param>
        public void ShowAfterRemoval(int index)
        {
            RefreshList();
            if (_ui != null)
                _ui.SelectAndShow(System.Math.Min(index, _songs.Count - 1));
        }

        /// <summary>Returns the text for the best result of a song. It is empty if the chart cannot be read.</summary>
        private static string BestText(SongListEntry song)
        {
            if (!song.Level.HasValue)
                return string.Empty;

            HighScoreStore.HighScoreEntry best = HighScoreStore.LoadBest(song.Directory);
            return best != null ? $"{best.grade}  {best.achievementRate:F1}%" : "Not played";
        }

        private async void OnChartSelected(int index)
        {
            if (_isLoading || index < 0 || index >= _songs.Count)
                return;

            _loadCts?.Cancel();
            _loadCts?.Dispose();

            var cts = new CancellationTokenSource();
            _loadCts = cts;

            _isLoading = true;
            if (_ui != null)
            {
                _ui.SetTitle("Loading...");
                _ui.SetInteractable(false);
            }

            string directory = _songs[index].Directory;
            ChartSession.Clear();

            try
            {
                var (chart, audio) = await ChartLoader.LoadAsync(directory, cts.Token);

                // If another selection started while we awaited, abandon this one.
                if (_loadCts != cts)
                {
                    cts.Dispose();
                    return;
                }

                ChartSession.Chart = chart;
                ChartSession.AudioClip = audio;
                ChartSession.ChartPath = directory;
                ChartSession.Autoplay = _ui != null && _ui.Autoplay;
                ChartSession.SyncCheck = _ui != null && _ui.SyncCheck;
                ChartSession.RivalView = _ui != null ? _ui.RivalView : RivalView.Show;
                ChartSession.StraightNotes = _ui != null && _ui.StraightNotes;
                ChartSession.ApproachTime = _ui != null ? _ui.ApproachTime : Constants.DefaultApproachTime;

                SettingsStore.Save(new SettingsStore.GameSettings
                {
                    ApproachTimeSec = ChartSession.ApproachTime,
                    RivalView = ChartSession.RivalView,
                    StraightNotes = ChartSession.StraightNotes,
                    Autoplay = ChartSession.Autoplay,
                    SyncCheck = ChartSession.SyncCheck
                });

                TransitionManager.LoadScene("GameplayScene");
            }
            catch (System.OperationCanceledException)
            {
                if (_loadCts == cts)
                {
                    _isLoading = false;
                    _ui?.SetInteractable(true);
                }
                // load was canceled (e.g., scene change or newer selection); do nothing
            }
            catch (System.Exception ex)
            {
                if (_loadCts == cts)
                {
                    Debug.LogError($"Failed to load chart from '{directory}': {ex.Message}");
                    _isLoading = false;
                    _ui?.SetTitle("Could not open this song");
                    _ui?.SetInteractable(true);
                }
            }
            finally
            {
                if (_loadCts == cts)
                {
                    cts.Dispose();
                    _loadCts = null;
                }
            }
        }

        private void OnCalibrate()
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = null;
            _isLoading = false;
            _ui?.SetInteractable(true);

            ChartSession.Clear();
            TransitionManager.LoadScene("CalibrationScene");
        }
    }
}

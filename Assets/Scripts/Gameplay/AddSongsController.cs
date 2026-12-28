using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// Adds songs from a file: opens the file picker, shows the songs, and installs them if the player agrees.
    /// It also removes a song that the player added.
    /// </summary>
    public sealed class AddSongsController : MonoBehaviour
    {
        [SerializeField] private ChartSelectUI _menu;
        [SerializeField] private AddSongsUI _ui;
        [SerializeField] private ChartSelectController _songList;

        private SongFilePicker.PickedFile _file;
        private SongPack _pack;
        private bool _hasReplaced;
        private List<string> _lostScores = new List<string>();
        private int _indexToRemove = -1;
        private bool _isBusy;

        private void Start()
        {
            _menu.OnAddSongs += OnAddSongs;
            _menu.OnRemove += OnRemove;
            _ui.OnCancel += Close;
            _ui.OnConfirm += OnConfirm;
        }

        private void OnDestroy()
        {
            _menu.OnAddSongs -= OnAddSongs;
            _menu.OnRemove -= OnRemove;
            _ui.OnCancel -= Close;
            _ui.OnConfirm -= OnConfirm;
            if (!_isBusy)
                CloseFile();
        }

        private async void OnAddSongs()
        {
            if (_isBusy)
                return;

            await RunAsync("Songs not added", async () =>
            {
                _ui.ShowBusy("Add songs", "Select a song file.");
                SongFilePicker.PickedFile file = await SongFilePicker.PickAsync();
                if (file == null)
                    _ui.Hide();
                else
                    await OpenAsync(file);
            });
        }

        /// <summary>Checks a file and shows its songs.</summary>
        private async Task OpenAsync(SongFilePicker.PickedFile file)
        {
            CloseFile();
            _file = file;
            _ui.ShowBusy("Add songs", "Checking the file...");

            // The path must be read on the main thread. The check can take some time, so it is on a different thread.
            string root = ChartRepository.ChartsRoot;
            (List<SongPackSong> replaced, List<SongPackSong> changed) = await Task.Run(() =>
            {
                _pack = SongPack.Open(file.Path);
                List<SongPackSong> found = _pack.FindReplaced(root);
                return (found, found.Where(song => _pack.ChangesNotes(root, song)).ToList());
            });

            // An old score is not correct for new notes.
            List<SongPackSong> lost = changed.Where(song => HighScoreStore.LoadBest(Path.Combine(root, song.Folder)) != null).ToList();
            _lostScores = lost.Select(song => Path.Combine(root, song.Folder)).ToList();

            _hasReplaced = replaced.Count > 0;
            if (_ui != null)
                _ui.ShowSongs(file.Name, _pack, replaced, lost);
        }

        private void OnRemove(int index)
        {
            if (_isBusy)
                return;

            _indexToRemove = index;
            _ui.ShowRemove(_songList.GetSong(index).Title);
        }

        private async void OnConfirm()
        {
            if (_isBusy)
                return;

            if (_indexToRemove >= 0)
                await RunAsync("Song not removed", RemoveAsync);
            else if (_pack != null)
                await RunAsync("Songs not added", AddAsync);
        }

        private async Task RemoveAsync()
        {
            int index = _indexToRemove;
            _indexToRemove = -1;
            string directory = _songList.GetSong(index).Directory;
            string root = ChartRepository.ChartsRoot;
            _ui.ShowBusy("Remove song", "Removing the song...");
            await Task.Run(() => InstalledSongs.Remove(root, directory));

            HighScoreStore.Remove(new[] { directory });
            if (_ui == null)
                return;

            _ui.Hide();
            _songList.ShowAfterRemoval(index);
        }

        private async Task AddAsync()
        {
            _ui.ShowBusy("Add songs", "Adding songs...");
            string root = ChartRepository.ChartsRoot;
            await Task.Run(() => _pack.Install(root, _hasReplaced));
            HighScoreStore.Remove(_lostScores);

            string first = _pack.Songs.First().Folder;
            CloseFile();
            if (_ui == null)
                return;

            _ui.Hide();
            _songList.ShowNewSong(Path.Combine(root, first));
        }

        /// <summary>Runs one step, and shows the error if it fails.</summary>
        /// <param name="errorTitle">Title of the panel if the step fails.</param>
        /// <param name="step">The work to do.</param>
        private async Task RunAsync(string errorTitle, Func<Task> step)
        {
            _isBusy = true;
            try
            {
                await step();
            }
            catch (Exception ex)
            {
                if (!(ex is SongPackException))
                    Debug.LogException(ex);

                string name = _file != null ? _file.Name : string.Empty;
                CloseFile();
                if (_ui != null)
                    _ui.ShowError(errorTitle, name, ex is SongPackException ? ex.Message : "Something went wrong. Try again.");
            }
            finally
            {
                _isBusy = false;

                // The scene can close during a step.
                if (this == null)
                    CloseFile();
            }
        }

        private void Close()
        {
            if (_isBusy)
                return;

            _indexToRemove = -1;
            CloseFile();
            _ui.Hide();
        }

        private void CloseFile()
        {
            _pack?.Dispose();
            _pack = null;
            _file?.DeleteCopy();
            _file = null;
        }
    }
}

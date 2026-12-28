using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Adds songs from a file: opens the file picker, shows the songs, and installs them if the player agrees.</summary>
    public sealed class AddSongsController : MonoBehaviour
    {
        [SerializeField] private ChartSelectUI _menu;
        [SerializeField] private AddSongsUI _ui;
        [SerializeField] private ChartSelectController _songList;

        private SongFilePicker.PickedFile _file;
        private SongPack _pack;
        private bool _hasReplaced;
        private bool _isBusy;

        private void Start()
        {
            _menu.OnAddSongs += OnAddSongs;
            _ui.OnCancel += Close;
            _ui.OnAdd += OnAdd;
        }

        private void OnDestroy()
        {
            _menu.OnAddSongs -= OnAddSongs;
            _ui.OnCancel -= Close;
            _ui.OnAdd -= OnAdd;
            if (!_isBusy)
                CloseFile();
        }

        private async void OnAddSongs()
        {
            if (_isBusy)
                return;

            await RunAsync(async () =>
            {
                _ui.ShowBusy("Select a song file.");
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
            _ui.ShowBusy("Checking the file...");

            // The path must be read on the main thread. The check can take some time, so it is on a different thread.
            string root = ChartRepository.ChartsRoot;
            List<SongPackSong> replaced = await Task.Run(() =>
            {
                _pack = SongPack.Open(file.Path);
                return _pack.FindReplaced(root);
            });

            _hasReplaced = replaced.Count > 0;
            if (_ui != null)
                _ui.ShowSongs(file.Name, _pack, replaced);
        }

        private async void OnAdd()
        {
            if (_isBusy || _pack == null)
                return;

            await RunAsync(async () =>
            {
                _ui.ShowBusy("Adding songs...");
                string root = ChartRepository.ChartsRoot;
                await Task.Run(() => _pack.Install(root, _hasReplaced));

                string first = _pack.Songs.First().Folder;
                CloseFile();
                if (_ui == null)
                    return;

                _ui.Hide();
                _songList.ShowNewSong(System.IO.Path.Combine(root, first));
            });
        }

        /// <summary>Runs one step, and shows the error if it fails.</summary>
        private async Task RunAsync(Func<Task> step)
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
                    _ui.ShowError(name, ex is SongPackException ? ex.Message : "Something went wrong. Try again.");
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

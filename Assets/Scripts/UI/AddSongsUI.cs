using System;
using System.Collections.Generic;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>The panel that shows the songs of a song file before the game adds them. It also shows errors, and asks before a song is removed.</summary>
    public sealed class AddSongsUI : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _fileText;
        [SerializeField] private Text _messageText;
        [SerializeField] private ScrollRect _list;
        [Tooltip("One row of the list. It stays hidden, and each song gets a copy.")]
        [SerializeField] private GameObject _rowTemplate;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Text _cancelLabel;
        [SerializeField] private Button _addButton;
        [SerializeField] private Text _addLabel;

        private readonly List<GameObject> _rows = new List<GameObject>();

        /// <summary>Fired when the player closes the panel and changes nothing.</summary>
        public event Action OnCancel;

        /// <summary>Fired when the player agrees to add or remove what the panel shows.</summary>
        public event Action OnConfirm;

        private void Awake()
        {
            _cancelButton.onClick.AddListener(() => OnCancel?.Invoke());
            _addButton.onClick.AddListener(() => OnConfirm?.Invoke());
        }

        private void Update()
        {
            // The Android back button is the Escape key.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && _panel.activeSelf && _cancelButton.gameObject.activeSelf)
                OnCancel?.Invoke();
        }

        /// <summary>Hides the panel.</summary>
        public void Hide()
        {
            ClearRows();
            _panel.SetActive(false);
        }

        /// <summary>Shows a text without buttons, while the game does something.</summary>
        /// <param name="title">What the player does.</param>
        /// <param name="message">What the game does now.</param>
        public void ShowBusy(string title, string message)
        {
            Show(title, string.Empty, message, canCancel: false);
        }

        /// <summary>Shows why the songs cannot be added or removed.</summary>
        /// <param name="title">What did not work.</param>
        /// <param name="fileName">Name of the file. It can be empty.</param>
        /// <param name="message">The reason, for the player.</param>
        public void ShowError(string title, string fileName, string message)
        {
            Show(title, FromFile(fileName), message, canCancel: true);
            _cancelLabel.text = "Close";
        }

        /// <summary>Asks the player before a song is removed.</summary>
        /// <param name="songTitle">Title of the song.</param>
        public void ShowRemove(string songTitle)
        {
            Show("Remove this song?", songTitle, "This deletes the song and its high score from this device. To play it again, add its song file again.", canCancel: true);
            _cancelLabel.text = "Cancel";
            ShowConfirm("Remove", DefaultVisualTheme.Rival);
        }

        /// <summary>Shows the songs of a file, and asks the player.</summary>
        /// <param name="fileName">Name of the file. It can be empty.</param>
        /// <param name="pack">The checked song file.</param>
        /// <param name="replaced">The songs that replace a song on the device.</param>
        /// <param name="lostScores">The songs of <paramref name="replaced"/> that have a high score which the game deletes.</param>
        public void ShowSongs(string fileName, SongPack pack, ICollection<SongPackSong> replaced, ICollection<SongPackSong> lostScores)
        {
            string size = $"{Math.Max(0.1, pack.TotalBytes / (1024.0 * 1024.0)):0.0} MB";
            string from = FromFile(fileName);
            Show(pack.Songs.Count == 1 ? "Add this song?" : "Add these songs?", from.Length > 0 ? $"{from}  -  {size}" : size, string.Empty, canCancel: true);
            _cancelLabel.text = "Cancel";
            _list.gameObject.SetActive(true);
            ShowConfirm(replaced.Count > 0 ? "Add and replace" : pack.Songs.Count == 1 ? "Add song" : $"Add {pack.Songs.Count} songs", DefaultVisualTheme.Accent);

            foreach (SongPackSong song in pack.Songs)
            {
                GameObject row = Instantiate(_rowTemplate, _list.content, false);
                row.SetActive(true);
                _rows.Add(row);

                bool isReplaced = replaced.Contains(song);
                SetText(row, "TitleText", song.Meta.Title);
                SetText(row, "LevelText", $"Level {song.Meta.Level}");
                Text status = SetText(row, "StatusText", StatusOf(song.Problems.Count, isReplaced, lostScores.Contains(song)));
                status.color = isReplaced || song.Problems.Count > 0 ? DefaultVisualTheme.Accent : DefaultVisualTheme.GradeGreat;
            }

            _list.content.anchoredPosition = Vector2.zero;
        }

        /// <summary>Returns the text below the title of a song.</summary>
        /// <param name="problems">Number of places that a player possibly cannot play.</param>
        /// <param name="isReplaced">True if the song replaces a song on the device.</param>
        /// <param name="losesScore">True if the notes changed, so that the game deletes the high score.</param>
        public static string StatusOf(int problems, bool isReplaced, bool losesScore)
        {
            string places = problems == 1 ? "1 place may be hard to play" : $"{problems} places may be hard to play";
            if (isReplaced)
            {
                string replaces = losesScore ? "Replaces your version and clears its score" : "Replaces your version";
                return problems > 0 ? $"{replaces}. {places}" : replaces;
            }

            return problems > 0 ? places : "Ready to play";
        }

        private void ShowConfirm(string label, Color color)
        {
            _addLabel.text = label;
            _addButton.targetGraphic.color = color;
            _addButton.gameObject.SetActive(true);
        }

        private void Show(string title, string file, string message, bool canCancel)
        {
            ClearRows();
            _titleText.text = title;
            _fileText.text = file;
            _messageText.text = message;
            _list.gameObject.SetActive(false);
            _addButton.gameObject.SetActive(false);
            _cancelButton.gameObject.SetActive(canCancel);
            _panel.SetActive(true);
        }

        private void ClearRows()
        {
            foreach (GameObject row in _rows)
            {
                // Destroy works at the end of the frame, so a new list must not count this row.
                row.SetActive(false);
                if (Application.isPlaying)
                    Destroy(row);
                else
                    DestroyImmediate(row);
            }

            _rows.Clear();
        }

        private static string FromFile(string fileName) => string.IsNullOrEmpty(fileName) ? string.Empty : $"From {fileName}";

        private static Text SetText(GameObject row, string child, string value)
        {
            var text = row.transform.Find(child).GetComponent<Text>();
            text.text = value;
            return text;
        }
    }
}

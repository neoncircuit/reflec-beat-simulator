using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>The pause button, the pause menu, and the count-in. The Android back button is the Escape key.</summary>
    public sealed class PauseUI : MonoBehaviour
    {
        [SerializeField] private Button _pauseButton;
        [SerializeField] private GameObject _menu;
        [SerializeField] private Text _songText;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _songListButton;
        [SerializeField] private GameObject _countIn;
        [SerializeField] private Text _countText;

        private bool _isLeaving;

        /// <summary>Fired when the player wants to pause.</summary>
        public event Action OnPauseRequested;

        /// <summary>Fired when the player wants to continue.</summary>
        public event Action OnResumeRequested;

        private void Awake()
        {
            _pauseButton.onClick.AddListener(() => OnPauseRequested?.Invoke());
            _resumeButton.onClick.AddListener(Resume);
            _retryButton.onClick.AddListener(() => Leave("GameplayScene"));
            _songListButton.onClick.AddListener(() => Leave("ChartSelectScene"));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Back();
        }

        /// <summary>Does what the back button does: pauses the song, or continues it from the menu.</summary>
        public void Back()
        {
            if (_menu.activeSelf)
                Resume();
            else
                OnPauseRequested?.Invoke();
        }

        /// <summary>Shows only the pause button.</summary>
        public void ShowPlaying() => Show(menu: false, countIn: false);

        /// <summary>Shows the menu.</summary>
        /// <param name="songTitle">Title of the song that is paused.</param>
        public void ShowMenu(string songTitle)
        {
            _songText.text = songTitle ?? string.Empty;
            Show(menu: true, countIn: false);
        }

        /// <summary>Shows the seconds that are left before the song continues.</summary>
        public void ShowCountIn(int seconds)
        {
            string text = seconds.ToString();
            if (_countText.text != text)
                _countText.text = text;

            Show(menu: false, countIn: true);
        }

        private void Show(bool menu, bool countIn)
        {
            _menu.SetActive(menu);
            _countIn.SetActive(countIn);
        }

        private void Resume()
        {
            // The scene is about to close, so the song must not start again.
            if (!_isLeaving)
                OnResumeRequested?.Invoke();
        }

        private void Leave(string sceneName)
        {
            _isLeaving = true;
            TransitionManager.LoadScene(sceneName);
        }
    }
}

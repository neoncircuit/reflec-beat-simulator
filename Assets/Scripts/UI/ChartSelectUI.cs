using System;
using System.Collections;
using System.Collections.Generic;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>Song list, play settings, and the Play button. A tap on a song selects it.</summary>
    public sealed class ChartSelectUI : MonoBehaviour
    {
        [SerializeField] private Text _titleText;
        [SerializeField] private Transform _content;
        [SerializeField] private GameObject _chartButtonPrefab;
        [SerializeField] private Toggle _autoplayToggle;
        [SerializeField] private Toggle _syncCheckToggle;
        [SerializeField] private Button _rivalViewButton;
        [SerializeField] private Text _rivalViewLabel;
        [SerializeField] private Button _notePathsButton;
        [SerializeField] private Text _notePathsLabel;
        [SerializeField] private Button _calibrateButton;
        [SerializeField] private Button _addSongsButton;
        [SerializeField] private Button _removeButton;
        [SerializeField] private ChartSelectLayout _layout;
        [SerializeField] private Button _playButton;
        [SerializeField] private Text _playLabel;
        [SerializeField] private Text _approachTimeLabel;
        [SerializeField] private Button _approachTimePrevButton;
        [SerializeField] private Button _approachTimeNextButton;
        [SerializeField] private PanelFadeSlide _rootFade;
        [SerializeField] private CanvasGroup _rootCanvasGroup;

        private readonly List<GameObject> _buttons = new List<GameObject>();
        private readonly List<string> _titles = new List<string>();
        private readonly List<bool> _isAdded = new List<bool>();
        private int _approachTimeIndex;
        private int _selected = -1;
        private bool _interactable = true;

        /// <summary>Fired with the index of the selected song when the player presses Play.</summary>
        public event Action<int> OnChartSelected;
        public event Action OnCalibrate;

        /// <summary>Fired when the player wants to add songs from a file.</summary>
        public event Action OnAddSongs;

        /// <summary>Fired with the index of the selected song when the player wants to remove it.</summary>
        public event Action<int> OnRemove;

        public bool Autoplay => _autoplayToggle != null && _autoplayToggle.isOn;
        public bool SyncCheck => _syncCheckToggle != null && _syncCheckToggle.isOn;
        /// <summary>The selected look of the rival.</summary>
        public RivalView RivalView { get; private set; }

        /// <summary>True if the player selected straight note paths.</summary>
        public bool StraightNotes { get; private set; }

        public double ApproachTime
        {
            get
            {
                if (_approachTimeIndex < 0 || _approachTimeIndex >= Constants.ApproachTimeOptions.Count)
                    return Constants.DefaultApproachTime;

                return Constants.ApproachTimeOptions[_approachTimeIndex];
            }
        }

        private void Awake()
        {
            EnsureRootFade();
            BindToggleValue(_autoplayToggle);
            BindToggleValue(_syncCheckToggle);
            UpdatePlayButton();
        }

        private void Start()
        {
            ApplySettings(SettingsStore.Load());
            UpdateApproachTimeLabel();

            if (_playButton != null)
                _playButton.onClick.AddListener(PlaySelected);

            if (_calibrateButton != null)
                _calibrateButton.onClick.AddListener(() => OnCalibrate?.Invoke());

            if (_addSongsButton != null)
                _addSongsButton.onClick.AddListener(() => OnAddSongs?.Invoke());

            if (_removeButton != null)
                _removeButton.onClick.AddListener(() => OnRemove?.Invoke(_selected));

            if (_rivalViewButton != null)
                _rivalViewButton.onClick.AddListener(NextRivalView);

            if (_notePathsButton != null)
                _notePathsButton.onClick.AddListener(NextNotePaths);

            if (_approachTimePrevButton != null)
                _approachTimePrevButton.onClick.AddListener(() => CycleApproachTime(-1));

            if (_approachTimeNextButton != null)
                _approachTimeNextButton.onClick.AddListener(() => CycleApproachTime(1));

            PlayEnterTransition();
        }

        private void OnDestroy()
        {
            if (_playButton != null)
                _playButton.onClick.RemoveAllListeners();

            if (_calibrateButton != null)
                _calibrateButton.onClick.RemoveAllListeners();

            if (_addSongsButton != null)
                _addSongsButton.onClick.RemoveAllListeners();

            if (_removeButton != null)
                _removeButton.onClick.RemoveAllListeners();

            if (_rivalViewButton != null)
                _rivalViewButton.onClick.RemoveAllListeners();

            if (_notePathsButton != null)
                _notePathsButton.onClick.RemoveAllListeners();

            if (_approachTimePrevButton != null)
                _approachTimePrevButton.onClick.RemoveAllListeners();

            if (_approachTimeNextButton != null)
                _approachTimeNextButton.onClick.RemoveAllListeners();
        }

        public void ApplySettings(SettingsStore.GameSettings settings)
        {
            if (settings == null)
                return;

            if (_autoplayToggle != null)
                _autoplayToggle.isOn = settings.Autoplay;

            if (_syncCheckToggle != null)
                _syncCheckToggle.isOn = settings.SyncCheck;

            SetRivalView(settings.RivalView);
            SetStraightNotes(settings.StraightNotes);

            SetApproachTimeIndexFromValue(settings.ApproachTimeSec);
        }

        /// <summary>Goes to the next look of the rival: Show, Dim, Hide, and then Show again.</summary>
        public void NextRivalView()
        {
            SetRivalView((RivalView)(((int)RivalView + 1) % 3));
        }

        /// <summary>Changes the note paths from Angled to Straight, or back.</summary>
        public void NextNotePaths()
        {
            SetStraightNotes(!StraightNotes);
        }

        private void SetRivalView(RivalView view)
        {
            RivalView = view;
            ShowChoice(_rivalViewLabel, view.ToString(), view == RivalView.Show);
        }

        private void SetStraightNotes(bool straight)
        {
            StraightNotes = straight;
            ShowChoice(_notePathsLabel, straight ? "Straight" : "Angled", !straight);
        }

        private static void ShowChoice(Text label, string choice, bool isDefault)
        {
            if (label == null)
                return;

            label.text = choice;
            label.color = isDefault ? DefaultVisualTheme.TextPrimary : DefaultVisualTheme.Accent;
        }

        private void CycleApproachTime(int delta)
        {
            int count = Constants.ApproachTimeOptions.Count;
            if (count == 0)
                return;

            _approachTimeIndex = (_approachTimeIndex + delta + count) % count;
            UpdateApproachTimeLabel();
        }

        private void SetApproachTimeIndexFromValue(double approachTimeSec)
        {
            _approachTimeIndex = IndexOfApproachTime(approachTimeSec);

            UpdateApproachTimeLabel();
        }

        /// <summary>Returns the index of a note speed, or the index of the default if there is no such speed.</summary>
        public static int IndexOfApproachTime(double approachTimeSec)
        {
            int fallback = 0;
            for (int i = 0; i < Constants.ApproachTimeOptions.Count; i++)
            {
                if (Math.Abs(Constants.ApproachTimeOptions[i] - approachTimeSec) < 1e-6)
                    return i;
                if (Math.Abs(Constants.ApproachTimeOptions[i] - Constants.DefaultApproachTime) < 1e-6)
                    fallback = i;
            }

            return fallback;
        }

        private void UpdateApproachTimeLabel()
        {
            if (_approachTimeLabel != null)
                _approachTimeLabel.text = $"{ApproachTime:0.00} s";
        }

        public void SetTitle(string title)
        {
            if (_titleText != null)
                _titleText.text = title;
        }

        public void ClearButtons()
        {
            foreach (GameObject button in _buttons)
            {
                if (button == null)
                    continue;

                var buttonComponent = button.GetComponent<Button>();
                if (buttonComponent != null)
                    buttonComponent.onClick.RemoveAllListeners();

                Destroy(button);
            }

            _buttons.Clear();
            _titles.Clear();
            _isAdded.Clear();
            _selected = -1;
            UpdatePlayButton();
        }

        /// <summary>Adds a card to the list.</summary>
        /// <param name="title">Title of the song.</param>
        /// <param name="artist">Artist of the song.</param>
        /// <param name="difficulty">Text for the level.</param>
        /// <param name="best">Text for the best result.</param>
        /// <param name="index">Index of the song, or -1 for a card that is not a song.</param>
        /// <param name="isAdded">True if the player added the song. Then the card has a tag, and the player can remove the song.</param>
        public void AddButton(string title, string artist, string difficulty, string best, int index, bool isAdded = false)
        {
            if (_content == null)
            {
                Debug.LogError("ChartSelectUI: _content is not assigned; cannot add button.");
                return;
            }

            if (_chartButtonPrefab == null)
            {
                Debug.LogError("ChartSelectUI: _chartButtonPrefab is not assigned; cannot add button.");
                return;
            }

            GameObject button = Instantiate(_chartButtonPrefab, _content, false);
            button.name = $"ChartButton_{index}";

            SetButtonText(button, "TitleText", title);
            SetButtonText(button, "ArtistText", artist);
            SetButtonText(button, "DifficultyText", difficulty);
            SetButtonText(button, "BestText", best);

            var buttonComponent = button.GetComponent<Button>();
            if (buttonComponent != null)
            {
                int capturedIndex = index;
                buttonComponent.onClick.AddListener(() => Select(capturedIndex));
            }

            _buttons.Add(button);
            _titles.Add(title);
            _isAdded.Add(isAdded);
            if (isAdded)
                ShowAddedTag(button);

            if (index >= 0 && _selected < 0)
                Select(index);
            else
                ShowSelected(button, false);

            StartCoroutine(FadeInCard(button, index));
        }

        /// <summary>Selects a song and highlights its card. The first song is selected at the start.</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= _buttons.Count)
                return;

            _selected = index;
            for (int i = 0; i < _buttons.Count; i++)
                ShowSelected(_buttons[i], i == index);

            UpdatePlayButton();
        }

        /// <summary>Selects a song and scrolls the list to its card.</summary>
        public void SelectAndShow(int index)
        {
            Select(index);
            if (index >= 0 && index < _buttons.Count)
                StartCoroutine(ScrollTo((RectTransform)_buttons[index].transform));
        }

        private IEnumerator ScrollTo(RectTransform card)
        {
            // The old cards are in the list until the end of this frame.
            yield return null;
            var scroll = _content.GetComponentInParent<ScrollRect>();
            if (card == null || scroll == null)
                yield break;

            Canvas.ForceUpdateCanvases();
            float hidden = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            float center = -card.localPosition.y - card.rect.center.y - scroll.viewport.rect.height / 2f;
            scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, Mathf.Clamp(center, 0f, hidden));
        }

        private void PlaySelected()
        {
            if (_selected >= 0)
                OnChartSelected?.Invoke(_selected);
        }

        private void UpdatePlayButton()
        {
            bool hasSong = _selected >= 0;
            if (_playButton != null)
                _playButton.interactable = hasSong && _interactable;

            if (_playLabel != null)
                _playLabel.text = hasSong ? $"Play {_titles[_selected]}" : "Play";

            if (_removeButton != null)
                _removeButton.interactable = _interactable;

            if (_layout != null)
                _layout.ShowRemove(hasSong && _isAdded[_selected]);
        }

        /// <summary>Shows the tag after the name of the artist. A long name gets smaller.</summary>
        private static void ShowAddedTag(GameObject card)
        {
            const float space = 20f;
            var tag = card.transform.Find("AddedTag") as RectTransform;
            var artist = card.transform.Find("ArtistText")?.GetComponent<Text>();
            if (tag == null || artist == null)
                return;

            RectTransform area = artist.rectTransform;
            float left = area.anchoredPosition.x;
            float width = Mathf.Min(artist.preferredWidth + 2f, area.sizeDelta.x - tag.sizeDelta.x - space);
            area.sizeDelta = new Vector2(width, area.sizeDelta.y);
            tag.anchoredPosition = new Vector2(left + width + space, tag.anchoredPosition.y);
            tag.gameObject.SetActive(true);
        }

        private static void ShowSelected(GameObject card, bool selected)
        {
            if (card == null)
                return;

            var image = card.GetComponent<Image>();
            if (image != null)
                image.color = selected ? DefaultVisualTheme.SurfaceSelected : DefaultVisualTheme.Surface;

            Transform strip = card.transform.Find("SelectedStrip");
            if (strip != null)
                strip.gameObject.SetActive(selected);
        }

        private static void SetButtonText(GameObject button, string childName, string text)
        {
            Transform child = button.transform.Find(childName);
            if (child != null && child.TryGetComponent(out Text label))
                label.text = text ?? string.Empty;
        }

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            UpdatePlayButton();
            if (_addSongsButton != null)
                _addSongsButton.interactable = interactable;

            foreach (GameObject button in _buttons)
            {
                if (button == null)
                    continue;

                var buttonComponent = button.GetComponent<Button>();
                if (buttonComponent != null)
                    buttonComponent.interactable = interactable;
            }
        }

        private void EnsureRootFade()
        {
            if (_rootFade != null)
                return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return;

            if (_rootCanvasGroup == null)
            {
                _rootCanvasGroup = canvas.GetComponent<CanvasGroup>();
                if (_rootCanvasGroup == null)
                    _rootCanvasGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            }

            _rootFade = canvas.GetComponent<PanelFadeSlide>();
            if (_rootFade == null)
                _rootFade = canvas.gameObject.AddComponent<PanelFadeSlide>();

            _rootFade.Configure(DefaultVisualTheme.ChartSelectEnterDuration, new Vector2(0f, 36f));
        }

        private void PlayEnterTransition()
        {
            if (_rootFade == null)
                return;

            if (_rootCanvasGroup != null)
                _rootCanvasGroup.alpha = 0f;

            _rootFade.Show();
        }

        /// <summary>Shows On or Off at the end of a settings row.</summary>
        private static void BindToggleValue(Toggle toggle)
        {
            if (toggle == null)
                return;

            Transform child = toggle.transform.Find("Value");
            if (child == null || !child.TryGetComponent(out Text value))
                return;

            void Refresh(bool isOn)
            {
                value.text = isOn ? "On" : "Off";
                value.color = isOn ? DefaultVisualTheme.Accent : DefaultVisualTheme.TextPrimary;
            }

            toggle.onValueChanged.AddListener(Refresh);
            Refresh(toggle.isOn);
        }

        private IEnumerator FadeInCard(GameObject button, int index)
        {
            var group = button.GetComponent<CanvasGroup>();
            if (group == null)
                group = button.AddComponent<CanvasGroup>();

            RectTransform rect = button.GetComponent<RectTransform>();
            Vector3 baseScale = Vector3.one;
            group.alpha = 0f;
            if (rect != null)
                rect.localScale = baseScale * 0.94f;

            float delay = index * DefaultVisualTheme.ChartCardStagger;
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            float elapsed = 0f;
            float duration = DefaultVisualTheme.ChartSelectEnterDuration;
            while (elapsed < duration)
            {
                if (button == null)
                    yield break;

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                group.alpha = t;
                if (rect != null)
                    rect.localScale = Vector3.Lerp(baseScale * 0.94f, baseScale, t);
                yield return null;
            }

            if (group != null)
                group.alpha = 1f;
            if (rect != null)
                rect.localScale = baseScale;
        }
    }
}

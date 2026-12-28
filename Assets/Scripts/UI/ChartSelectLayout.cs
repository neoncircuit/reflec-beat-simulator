using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>
    /// Moves the play settings on a short screen, such as a phone in landscape, so that the Play button does
    /// not cover them. The layout of the scene is for a tablet, and a tall screen keeps it.
    /// </summary>
    public sealed class ChartSelectLayout : MonoBehaviour
    {
        /// <summary>The tablet layout needs this canvas height.</summary>
        public const float MinTabletHeight = 1160f;

        [SerializeField] private RectTransform _title;
        [SerializeField] private RectTransform _addSongsButton;
        [SerializeField] private RectTransform _settings;
        [SerializeField] private RectTransform _settingsTitle;
        [Tooltip("The rows of the play settings, from top to bottom.")]
        [SerializeField] private RectTransform[] _rows;
        [SerializeField] private RectTransform _calibrateButton;
        [SerializeField] private Text _calibrateLabel;
        [Tooltip("Only for a song that the player added. On a tablet, it takes half of the calibrate button.")]
        [SerializeField] private RectTransform _removeButton;
        [SerializeField] private RectTransform _playButton;

        private bool _hasRemove;
        private RectTransform[] _parts;
        private Vector2[] _tabletPositions;
        private Vector2[] _tabletSizes;

        private void Start()
        {
            Apply(((RectTransform)transform).rect.height);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                Apply(((RectTransform)transform).rect.height);
        }

        /// <summary>Shows or hides the Remove button, and makes space for it.</summary>
        public void ShowRemove(bool show)
        {
            _hasRemove = show;
            Apply(((RectTransform)transform).rect.height);
        }

        /// <summary>Selects the phone layout or the tablet layout.</summary>
        /// <param name="canvasHeight">Height of the screen, in canvas units.</param>
        public void Apply(float canvasHeight)
        {
            // Unity can send a size of zero before the canvas is ready.
            if (canvasHeight <= 0f || _settings == null)
                return;

            RememberTabletLayout();
            for (int i = 0; i < _parts.Length; i++)
                Place(_parts[i], _tabletPositions[i], _tabletSizes[i]);

            _removeButton.gameObject.SetActive(_hasRemove);
            bool isTablet = canvasHeight >= MinTabletHeight;
            _calibrateLabel.text = isTablet && !_hasRemove ? "Calibrate timing" : "Calibrate";
            if (isTablet)
            {
                if (_hasRemove)
                {
                    float shift = _removeButton.sizeDelta.x + 16f;
                    Place(_calibrateButton, _calibrateButton.anchoredPosition + Vector2.left * shift, _calibrateButton.sizeDelta + Vector2.left * shift);
                }

                return;
            }

            Place(_settings, new Vector2(_settings.anchoredPosition.x, -40f), new Vector2(_settings.sizeDelta.x, 588f));
            Place(_settingsTitle, new Vector2(_settingsTitle.anchoredPosition.x, -28f), _settingsTitle.sizeDelta);
            float y = -88f;
            foreach (RectTransform row in _rows)
            {
                Place(row, new Vector2(row.anchoredPosition.x, y), row.sizeDelta);
                y -= row.sizeDelta.y;
            }

            // Above the song list: the title, "Remove", "Add songs", and "Calibrate" at the right edge of the list.
            // The place of "Remove" is empty for a song of the game, so the other buttons never move.
            Place(_title, _title.anchoredPosition, new Vector2(412f, _title.sizeDelta.y));
            Place(_addSongsButton, new Vector2(-940f, -76f), new Vector2(240f, 92f));
            Place(_calibrateButton, new Vector2(-714f, -76f), new Vector2(210f, 92f));
            Place(_removeButton, new Vector2(-1196f, -76f), new Vector2(190f, 92f));
            Place(_playButton, new Vector2(_playButton.anchoredPosition.x, 48f), _playButton.sizeDelta);
        }

        private void RememberTabletLayout()
        {
            if (_parts != null)
                return;

            _parts = new RectTransform[_rows.Length + 7];
            _rows.CopyTo(_parts, 0);
            _parts[_rows.Length] = _settings;
            _parts[_rows.Length + 1] = _settingsTitle;
            _parts[_rows.Length + 2] = _calibrateButton;
            _parts[_rows.Length + 3] = _playButton;
            _parts[_rows.Length + 4] = _title;
            _parts[_rows.Length + 5] = _addSongsButton;
            _parts[_rows.Length + 6] = _removeButton;

            _tabletPositions = new Vector2[_parts.Length];
            _tabletSizes = new Vector2[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
            {
                _tabletPositions[i] = _parts[i].anchoredPosition;
                _tabletSizes[i] = _parts[i].sizeDelta;
            }
        }

        private static void Place(RectTransform part, Vector2 position, Vector2 size)
        {
            part.anchoredPosition = position;
            part.sizeDelta = size;
        }
    }
}

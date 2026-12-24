using System.Collections;
using ReflecBeatSimulator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>In-game HUD for score, combo, rate, and judgment feedback.</summary>
    public sealed class GameplayUI : MonoBehaviour
    {
        [SerializeField] private Text _scoreText;
        [SerializeField] private Text _comboText;
        [SerializeField] private Text _judgmentText;

        private float _judgmentTimer;
        private const float JudgmentDisplayDuration = 0.5f;
        private const int JudgmentFontSize = 48;
        private const float JudgmentPopScale = 1.3f;
        private const float JudgmentPopDuration = 0.12f;

        [SerializeField] private CanvasGroup _hudGroup;

        private RectTransform _judgmentRect;
        private Coroutine _judgmentPop;
        private Coroutine _hudFade;
        private Camera _worldCamera;

        private void Awake()
        {
            if (_judgmentText != null)
                _judgmentRect = _judgmentText.GetComponent<RectTransform>();
            _worldCamera = Camera.main;
        }

        private void OnEnable()
        {
            ResetJudgmentScale();
            PlayHudFadeIn();
        }

        private void OnDisable()
        {
            if (_judgmentPop != null)
            {
                StopCoroutine(_judgmentPop);
                _judgmentPop = null;
            }

            if (_hudFade != null)
            {
                StopCoroutine(_hudFade);
                _hudFade = null;
            }

            ResetJudgmentScale();
        }

        private void Update()
        {
            if (_judgmentTimer > 0f)
            {
                _judgmentTimer -= Time.unscaledDeltaTime;
                if (_judgmentTimer <= 0f && _judgmentText != null)
                    _judgmentText.gameObject.SetActive(false);
            }
        }

        public void SetScore(Score score)
        {
            if (_scoreText != null)
                _scoreText.text = $"{score.AchievementRate:F1}%";

            if (_comboText != null)
                _comboText.text = score.Combo.ToString();
        }

        /// <summary>Shows the judgment text at the default HUD position.</summary>
        public void ShowJudgment(Judgment grade)
        {
            ShowJudgment(grade, null);
        }

        /// <summary>Shows the judgment text at the world position of the note that was hit.</summary>
        public void ShowJudgment(Judgment grade, Vector3? worldPosition)
        {
            if (_judgmentText == null)
                return;

            _judgmentText.gameObject.SetActive(true);
            _judgmentText.text = grade.ToString().ToUpperInvariant();
            _judgmentText.color = DefaultVisualTheme.ColorForGrade(grade);
            _judgmentText.fontSize = JudgmentFontSize;
            _judgmentTimer = JudgmentDisplayDuration;

            if (worldPosition.HasValue)
                PositionAtWorld(worldPosition.Value);

            PopJudgment();
        }

        private void PositionAtWorld(Vector3 worldPosition)
        {
            if (_judgmentRect == null)
                return;

            Camera camera = _worldCamera ?? Camera.main;
            if (camera == null)
                return;

            Canvas canvas = _judgmentRect.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;

            RectTransform canvasRect = canvas.transform as RectTransform;
            if (canvasRect == null)
                return;

            Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);
            Camera renderCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, renderCamera, out Vector2 localPoint))
                return;

            Vector2 pivotReference = new Vector2(
                Mathf.Lerp(canvasRect.rect.xMin, canvasRect.rect.xMax,
                    _judgmentRect.anchorMin.x + _judgmentRect.pivot.x * (_judgmentRect.anchorMax.x - _judgmentRect.anchorMin.x)),
                Mathf.Lerp(canvasRect.rect.yMin, canvasRect.rect.yMax,
                    _judgmentRect.anchorMin.y + _judgmentRect.pivot.y * (_judgmentRect.anchorMax.y - _judgmentRect.anchorMin.y)));

            _judgmentRect.anchoredPosition = localPoint - pivotReference;
        }

        private void PopJudgment()
        {
            if (_judgmentRect == null)
                return;

            if (_judgmentPop != null)
                StopCoroutine(_judgmentPop);

            _judgmentPop = StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            ResetJudgmentScale();
            Vector3 target = Vector3.one * JudgmentPopScale;
            float elapsed = 0f;

            while (elapsed < JudgmentPopDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / JudgmentPopDuration;
                _judgmentRect.localScale = Vector3.Lerp(Vector3.one, target, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            _judgmentRect.localScale = target;
            elapsed = 0f;

            while (elapsed < JudgmentPopDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / JudgmentPopDuration;
                _judgmentRect.localScale = Vector3.Lerp(target, Vector3.one, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            _judgmentRect.localScale = Vector3.one;
            _judgmentPop = null;
        }

        private void ResetJudgmentScale()
        {
            if (_judgmentRect != null)
                _judgmentRect.localScale = Vector3.one;
        }

        private void PlayHudFadeIn()
        {
            if (_hudFade != null)
                StopCoroutine(_hudFade);

            _hudFade = StartCoroutine(HudFadeRoutine());
        }

        private IEnumerator HudFadeRoutine()
        {
            SetHudAlpha(0f);
            float elapsed = 0f;
            float duration = DefaultVisualTheme.HudFadeDuration;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetHudAlpha(Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }

            SetHudAlpha(1f);
            _hudFade = null;
        }

        private void SetHudAlpha(float alpha)
        {
            if (_hudGroup != null)
                _hudGroup.alpha = alpha;
        }
    }
}

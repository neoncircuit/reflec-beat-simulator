using System.Collections;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Visual representation of a single chart note. Position is driven by song time.</summary>
    public sealed class NoteObject : MonoBehaviour
    {
        private const float DefaultSpriteWidth = 1.28f;

        [Header("Bounce (visual-only)")]
        [SerializeField] private bool _enableBounce = true;
        [SerializeField] private int _wallHits = 2;
        [SerializeField] private float _spriteWidth = DefaultSpriteWidth;

        [Header("Bounce Glow")]
        [SerializeField] private float _bounceGlowDuration = 0.18f;

        [Header("Afterimage trail (visual-only)")]
        [SerializeField] private Sprite _trailSprite;
        [SerializeField] private Material _trailMaterial;

        /// <summary>Number of light dots behind a moving note.</summary>
        public const int TrailLength = 9;

        /// <summary>Distance between two dots, as a fraction of the approach.</summary>
        public const float TrailStep = 0.03f;

        private const float TrailMaxAlpha = 0.34f;
        private const float TrailMinScale = 0.3f;

        private SpriteRenderer[] _trail;
        private Note _note;
        private PlayfieldRenderer _playfield;
        private NoteObjectPool _pool;
        private double _approachTime;
        private float _visualX;
        private float _bounceDirection = 1f;
        private bool _isRival;
        private bool _baseEnableBounce;
        private bool _isPlayingEffect;
        private int _lastBounceSegment;
        private Color _baseColor;
        private Coroutine _activeGlow;

        private const float HitEffectDuration = 0.12f;
        private const float HitEffectScale = 1.35f;

        public bool IsJudged { get; private set; }
        public bool IsHeld { get; private set; }
        public Note Note => _note;

        private void Awake()
        {
            _baseEnableBounce = _enableBounce;
        }

        /// <summary>Initializes the note with its chart data and playfield context.</summary>
        public void Initialize(Note note, PlayfieldRenderer playfield, double approachTime, float visualX, NoteObjectPool pool = null)
        {
            _note = note;
            _pool = pool;
            _isRival = note != null && note.IsRival;
            _playfield = playfield;
            _approachTime = approachTime > 0.0 ? approachTime : Constants.DefaultApproachTime;
            _visualX = visualX;
            _bounceDirection = visualX < 0.5f ? 1f : -1f;
            _enableBounce = _baseEnableBounce && !_isRival;
            _lastBounceSegment = -1;
            transform.localScale = Vector3.one * (_playfield.NoteWorldWidth / _spriteWidth);

            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.color = ColorForType(note);

            ApplyTint(note);

            if (renderer != null)
                _baseColor = renderer.color;

            TintTrail();
        }

        private static Color ColorForType(Note note)
        {
            if (note == null)
                return DefaultVisualTheme.NoteTap;

            switch (note.Type)
            {
                case NoteType.Long:
                    return DefaultVisualTheme.NoteLong;
                case NoteType.Vertical:
                    return DefaultVisualTheme.NoteVertical;
                case NoteType.Top:
                    return DefaultVisualTheme.NoteTop;
                case NoteType.BigBang:
                    return DefaultVisualTheme.NoteBigBang;
                default:
                    return DefaultVisualTheme.NoteTap;
            }
        }

        /// <summary>Updates position based on the current song time. Call from GameController.Update.</summary>
        public void UpdatePosition(double songTime)
        {
            if (IsJudged)
                return;

            if (IsHeld)
            {
                transform.position = GetTargetPosition();
                HideTrail();
                return;
            }

            float progress = Mathf.Clamp01(1f - (float)((_note.TimeSec - songTime) / _approachTime));
            transform.position = GetPositionAt(progress);
            UpdateTrail(progress);

            if (ShouldBounce())
            {
                int segment = Mathf.FloorToInt(progress * _wallHits);
                if (segment > _lastBounceSegment)
                {
                    _lastBounceSegment = segment;
                    TriggerBounceGlow();
                }
            }
        }

        /// <summary>Returns the world position at a point of the approach.</summary>
        /// <param name="progress">0 at the spawn position, 1 at the target.</param>
        public Vector3 GetPositionAt(float progress)
        {
            Vector3 position = Vector3.Lerp(GetSpawnPosition(), GetTargetPosition(), progress);
            if (ShouldBounce())
                position.x = _playfield.GetWorldPosition(
                    BounceMath.BounceX(_visualX, progress, _wallHits, _bounceDirection)).x;

            return position;
        }

        /// <summary>Puts the dots where the note was a short time ago. They show the bounce path.</summary>
        private void UpdateTrail(float progress)
        {
            if (_trailSprite == null)
                return;

            if (_trail == null)
                CreateTrail();

            for (int i = 0; i < _trail.Length; i++)
            {
                float past = progress - (i + 1) * TrailStep;
                bool visible = past > 0f;
                if (_trail[i].enabled != visible)
                    _trail[i].enabled = visible;

                if (visible)
                    _trail[i].transform.position = GetPositionAt(past);
            }
        }

        private void CreateTrail()
        {
            _trail = new SpriteRenderer[TrailLength];
            // The dots start as wide as the note, whatever the size of the image.
            float fullSize = _spriteWidth / _trailSprite.bounds.size.x;
            for (int i = 0; i < TrailLength; i++)
            {
                var go = new GameObject($"Trail{i}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * fullSize * Mathf.Lerp(1f, TrailMinScale, (i + 1f) / TrailLength);

                var dot = go.AddComponent<SpriteRenderer>();
                dot.sprite = _trailSprite;
                dot.sharedMaterial = _trailMaterial;
                dot.sortingOrder = -1;
                dot.enabled = false;
                _trail[i] = dot;
            }

            TintTrail();
        }

        private void TintTrail()
        {
            if (_trail == null)
                return;

            for (int i = 0; i < _trail.Length; i++)
            {
                float fade = 1f - (float)i / _trail.Length;
                Color color = _baseColor;
                color.a = TrailMaxAlpha * fade * fade;
                _trail[i].color = color;
            }
        }

        private void HideTrail()
        {
            if (_trail == null)
                return;

            foreach (SpriteRenderer dot in _trail)
                dot.enabled = false;
        }

        /// <summary>Marks the note as judged and plays a brief pop effect before returning it to the pool.</summary>
        public void MarkJudged()
        {
            if (IsJudged || _isPlayingEffect)
                return;

            IsJudged = true;
            HideTrail();
            StartCoroutine(HitEffectCoroutine());
        }

        /// <summary>Returns the object to its pool without marking it judged.</summary>
        public void ReturnToPool()
        {
            if (_pool != null && _note != null)
                _pool.Release(this, _note.Type);
            else
                Destroy(gameObject);
        }

        /// <summary>Resets runtime state so the object can be reused from the pool.</summary>
        public void ResetState()
        {
            StopAllCoroutines();
            _activeGlow = null;
            IsJudged = false;
            IsHeld = false;
            _isPlayingEffect = false;
            _lastBounceSegment = -1;
            HideTrail();
        }

        /// <summary>Locks the note at the judgment line while a long note is being held.</summary>
        public void MarkHeld()
        {
            IsHeld = true;
        }

        private IEnumerator HitEffectCoroutine()
        {
            _isPlayingEffect = true;
            Vector3 baseScale = transform.localScale;
            Vector3 targetScale = baseScale * HitEffectScale;
            float elapsed = 0f;

            while (elapsed < HitEffectDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / HitEffectDuration;
                transform.localScale = Vector3.Lerp(baseScale, targetScale, Mathf.Sin(t * Mathf.PI));
                yield return null;
            }

            transform.localScale = baseScale;
            _isPlayingEffect = false;
            ReturnToPool();
        }

        private void TriggerBounceGlow()
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
                return;

            if (_activeGlow != null)
            {
                StopCoroutine(_activeGlow);
                _activeGlow = null;
            }

            _activeGlow = StartCoroutine(GlowCoroutine(renderer, DefaultVisualTheme.BounceFlash, _bounceGlowDuration));
        }

        private IEnumerator GlowCoroutine(SpriteRenderer renderer, Color glowColor, float duration)
        {
            renderer.color = glowColor;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                renderer.color = Color.Lerp(glowColor, _baseColor, t);
                yield return null;
            }

            renderer.color = _baseColor;
            _activeGlow = null;
        }

        private bool IsTopNote()
        {
            return _note != null && _note.Type == NoteType.Top;
        }

        private void ApplyTint(Note note)
        {
            if (note == null)
                return;

            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
                return;

            if (note.IsGold)
                renderer.color = DefaultVisualTheme.NoteGold;
            else if (note.IsRival)
                renderer.color = DefaultVisualTheme.NoteRival;
        }

        private bool ShouldBounce()
        {
            if (!_enableBounce || _note == null)
                return false;

            // Only special (gold) notes bounce in the original; straight-shot types never do.
            if (!_note.IsGold)
                return false;

            return _note.Type != NoteType.Top
                && _note.Type != NoteType.BigBang
                && _note.Type != NoteType.Vertical;
        }

        private Vector3 GetSpawnPosition()
        {
            if (IsTopNote())
                return _playfield.GetTopSpawnPosition(_note.Zone);

            if (_isRival)
                return _playfield.GetRivalSpawnPosition(_visualX);

            return _playfield.GetSpawnPosition(_visualX);
        }

        private Vector3 GetTargetPosition()
        {
            if (IsTopNote())
                return _playfield.GetTopWorldPosition(_note.Zone);

            if (_isRival)
                return _playfield.GetRivalTargetPosition(_visualX);

            return _playfield.GetWorldPosition(_visualX);
        }
    }
}

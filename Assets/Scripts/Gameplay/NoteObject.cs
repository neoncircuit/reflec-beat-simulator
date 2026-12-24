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

        [Header("Center mark, in the color of the owner")]
        [SerializeField] private SpriteRenderer _mark;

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

        private const float TopNoteSize = 1.45f;
        private const int FirstOrder = 2;
        private const int OrderCount = 200;
        private static int _nextOrder;

        private const float TrailMaxAlpha = 0.34f;
        private const float TrailMinScale = 0.3f;

        private const float TailWidth = 0.5f;
        private const float TailAlpha = 0.5f;
        private const float TailHeldAlpha = 0.95f;
        private const float TailMissedAlpha = 0.18f;
        private const int BouncingTailPoints = 33;

        private LineRenderer _tail;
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
        private int _wallsHit;
        private Color _baseColor;
        private Color _ownerColor;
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
            _wallsHit = 0;
            // Top notes are larger, so that they almost fill their circle.
            float size = IsTopNote() ? _playfield.NoteWorldWidth * TopNoteSize : _playfield.NoteWorldWidth;
            transform.localScale = Vector3.one * (size / _spriteWidth);

            _baseColor = DefaultVisualTheme.ColorForBody(note);
            _ownerColor = DefaultVisualTheme.ColorForOwner(note);

            // Each note gets its own pair of orders, so that a mark is never on top of another note.
            _nextOrder = (_nextOrder + 2) % OrderCount;
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = _baseColor;
                renderer.sortingOrder = FirstOrder + _nextOrder;
            }

            if (_mark != null)
            {
                _mark.color = _ownerColor;
                _mark.sortingOrder = FirstOrder + _nextOrder + 1;
            }

            TintTrail();
        }

        /// <summary>Updates position based on the current song time. Call from GameController.Update.</summary>
        /// <param name="songTime">Current song time, in seconds.</param>
        /// <param name="inputOffsetSec">Calibrated input offset. The start of a long note can be hit later by this time.</param>
        public void UpdatePosition(double songTime, double inputOffsetSec = 0.0)
        {
            if (IsJudged)
                return;

            if (IsHeld)
            {
                transform.position = GetTargetPosition();
                HideTrail();
                UpdateTail(1f, songTime, inputOffsetSec);
                return;
            }

            float progress = ProgressOf(_note.TimeSec, songTime);
            transform.position = GetPositionAt(progress);
            if (_note.Type == NoteType.Long)
                UpdateTail(progress, songTime, inputOffsetSec);
            else
                UpdateTrail(progress);

            if (ShouldBounce())
            {
                int wallsHit = BounceMath.CountWallHits(_visualX, progress, _wallHits, _bounceDirection);
                if (wallsHit > _wallsHit)
                {
                    _wallsHit = wallsHit;
                    TriggerBounceGlow();
                }
            }
        }

        /// <summary>Returns the progress, 0 to 1, of something that gets to the target at a given time.</summary>
        private float ProgressOf(double hitTime, double songTime)
        {
            return Mathf.Clamp01(1f - (float)((hitTime - songTime) / _approachTime));
        }

        /// <summary>
        /// Draws the bar behind a long note. Its far end gets to the target at the release time,
        /// so the bar becomes shorter during the hold. Visual only: judgment does not use it.
        /// </summary>
        private void UpdateTail(float headProgress, double songTime, double inputOffsetSec)
        {
            if (_tail == null)
                CreateTail();

            float endProgress = ProgressOf(_note.EndTimeSec, songTime);
            _tail.enabled = endProgress < headProgress;
            if (!_tail.enabled)
                return;

            // A bar that bounces needs more points, to follow the path.
            int points = ShouldBounce() ? BouncingTailPoints : 2;
            _tail.positionCount = points;
            for (int i = 0; i < points; i++)
                _tail.SetPosition(i, GetPositionAt(Mathf.Lerp(headProgress, endProgress, i / (points - 1f))));

            bool missedStart = !IsHeld && !_isRival && Judge.IsTooLate(songTime - inputOffsetSec, _note.TimeSec);
            Color color = _ownerColor;
            color.a = IsHeld ? TailHeldAlpha : missedStart ? TailMissedAlpha : TailAlpha;
            _tail.startColor = color;
            _tail.endColor = color;
        }

        private void CreateTail()
        {
            var go = new GameObject("Tail");
            go.transform.SetParent(transform, false);
            _tail = go.AddComponent<LineRenderer>();
            _tail.useWorldSpace = true;
            _tail.sharedMaterial = _trailMaterial;
            _tail.widthMultiplier = _playfield.NoteWorldWidth * TailWidth;
            // Between the judgment line and the notes.
            _tail.sortingOrder = 1;
        }

        private void HideTail()
        {
            if (_tail != null)
                _tail.enabled = false;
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
                Color color = _ownerColor;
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
            HideTail();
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
            _wallsHit = 0;
            HideTrail();
            HideTail();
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
            // Rival notes go away from the player: from the line or the circle, up to the rival.
            if (IsTopNote())
                return _isRival ? _playfield.GetTopWorldPosition(_note.Zone) : _playfield.GetTopSpawnPosition(_note.Zone);

            if (_isRival)
                return _playfield.GetRivalSpawnPosition(_visualX);

            return _playfield.GetSpawnPosition(_visualX);
        }

        private Vector3 GetTargetPosition()
        {
            if (IsTopNote())
                return _isRival ? _playfield.GetTopSpawnPosition(_note.Zone) : _playfield.GetTopWorldPosition(_note.Zone);

            if (_isRival)
                return _playfield.GetRivalTargetPosition(_visualX);

            return _playfield.GetWorldPosition(_visualX);
        }
    }
}

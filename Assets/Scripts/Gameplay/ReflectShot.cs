using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// The gold puck that goes to the rival when the player uses Just Reflect. It bounces off one wall.
    /// This is visual only. The song time moves it, so it stops during a pause.
    /// </summary>
    public sealed class ReflectShot : MonoBehaviour
    {
        /// <summary>Time from the player's line to the rival's line, in seconds.</summary>
        public const double FlightSec = 0.65;

        /// <summary>Time that the ring at the rival's line is on the screen, in seconds.</summary>
        public const double BurstSec = 0.45;

        private const int TailLength = 34;
        private const float TailStep = 0.0125f;
        private const int RingPoints = 48;
        // Behind the notes and their trails, so that the shot cannot hide a note.
        private const int TailOrder = -5;

        private SpriteRenderer[] _tail;
        private SpriteRenderer _halo;
        private SpriteRenderer _head;
        private SpriteRenderer _core;
        private LineRenderer _ring;
        private PlayfieldRenderer _playfield;
        private NotePath _path;
        private double _startSec;
        private float _opacity;
        private bool _isActive;
        private int _wallsHit;
        private Material _material;

        /// <summary>True from the launch until the shot gets to the rival's line.</summary>
        public bool IsInFlight { get; private set; }

        /// <summary>Makes a shot that is not on the screen.</summary>
        /// <param name="playfield">The playfield that the shot moves on.</param>
        /// <param name="sprite">A round image.</param>
        /// <param name="material">The material for the image and the ring.</param>
        public static ReflectShot Create(PlayfieldRenderer playfield, Sprite sprite, Material material)
        {
            var shot = new GameObject("ReflectShot").AddComponent<ReflectShot>();
            shot._playfield = playfield;
            shot._material = material;
            shot._tail = new SpriteRenderer[TailLength];
            for (int i = 0; i < TailLength; i++)
                shot._tail[i] = shot.CreateDot("Tail", sprite, material, Mathf.Lerp(0.95f, 0.25f, (i + 1f) / TailLength), TailOrder);

            shot._halo = shot.CreateDot("Halo", sprite, material, 1.9f, TailOrder);
            shot._head = shot.CreateDot("Head", sprite, material, 1.05f, TailOrder + 1);
            shot._core = shot.CreateDot("Core", sprite, material, 0.55f, TailOrder + 2);

            shot._ring = new GameObject("Ring").AddComponent<LineRenderer>();
            shot._ring.transform.SetParent(shot.transform, false);
            shot._ring.sharedMaterial = material;
            shot._ring.useWorldSpace = true;
            shot._ring.loop = true;
            shot._ring.positionCount = RingPoints;
            shot._ring.sortingOrder = TailOrder;
            shot.Stop();
            return shot;
        }

        /// <summary>Starts the shot.</summary>
        /// <param name="startX">Normalized X on the player's line.</param>
        /// <param name="songTime">Song time now, in seconds.</param>
        /// <param name="opacity">1 for full color. A smaller value makes the shot weaker.</param>
        public void Launch(float startX, double songTime, float opacity = 1f)
        {
            _path = NotePathPlanner.ReflectPath(startX);
            _startSec = songTime;
            _opacity = opacity;
            _isActive = true;
            _wallsHit = 0;
            IsInFlight = true;
            UpdatePosition(songTime);
        }

        /// <summary>Moves the shot.</summary>
        /// <param name="songTime">Song time now, in seconds.</param>
        /// <returns>True in the frame in which the shot gets to the rival's line.</returns>
        public bool UpdatePosition(double songTime)
        {
            if (!_isActive)
                return false;

            float progress = (float)((songTime - _startSec) / FlightSec);
            if (songTime >= _startSec + FlightSec + BurstSec)
            {
                bool landsNow = IsInFlight;
                Stop();
                return landsNow;
            }

            for (; _wallsHit < _path.WallHitsAt(progress); _wallsHit++)
            {
                Color color = DefaultVisualTheme.Accent;
                color.a = _opacity;
                _playfield.PlayWallSpark(GetPositionAt(_path.WallProgress(_wallsHit)).y, _path.IsRightWall(_wallsHit), color, songTime, _material);
            }

            for (int i = 0; i < _tail.Length; i++)
            {
                float fade = 1f - (i + 1f) / _tail.Length;
                Draw(_tail[i], progress - (i + 1) * TailStep, DefaultVisualTheme.Accent, 0.55f * fade * fade);
            }

            Draw(_halo, progress, DefaultVisualTheme.Accent, 0.22f);
            Draw(_head, progress, DefaultVisualTheme.Accent, 1f);
            Draw(_core, progress, Color.white, 1f);
            DrawRing((float)((songTime - _startSec - FlightSec) / BurstSec));

            bool lands = IsInFlight && progress >= 1f;
            if (lands)
                IsInFlight = false;
            return lands;
        }

        /// <summary>Removes the shot from the screen.</summary>
        public void Stop()
        {
            _isActive = false;
            IsInFlight = false;
            foreach (SpriteRenderer dot in _tail)
                dot.enabled = false;
            _halo.enabled = false;
            _head.enabled = false;
            _core.enabled = false;
            _ring.enabled = false;
        }

        /// <summary>Returns the world position at a point of the path.</summary>
        /// <param name="progress">0 at the player's line, 1 at the rival's line.</param>
        public Vector3 GetPositionAt(float progress)
        {
            Vector3 position = _playfield.GetWorldPosition(_path.At(progress));
            position.y = Mathf.Lerp(_playfield.JudgmentLineY, _playfield.RivalLineY, progress);
            return position;
        }

        private void Draw(SpriteRenderer dot, float progress, Color color, float alpha)
        {
            dot.enabled = progress >= 0f && progress < 1f;
            if (!dot.enabled)
                return;

            color.a = alpha * _opacity;
            dot.color = color;
            dot.transform.position = GetPositionAt(progress);
        }

        private void DrawRing(float progress)
        {
            _ring.enabled = progress >= 0f;
            if (!_ring.enabled)
                return;

            Color color = DefaultVisualTheme.Accent;
            color.a = (1f - progress) * _opacity;
            _ring.startColor = color;
            _ring.endColor = color;
            _ring.widthMultiplier = Mathf.Lerp(0.35f, 0.02f, progress);

            Vector3 center = GetPositionAt(1f);
            float radius = Mathf.Lerp(0.4f, 2.2f, Mathf.Sqrt(progress));
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                _ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
        }

        private SpriteRenderer CreateDot(string dotName, Sprite sprite, Material material, float size, int order)
        {
            var dot = new GameObject(dotName).AddComponent<SpriteRenderer>();
            dot.transform.SetParent(transform, false);
            dot.transform.localScale = Vector3.one * (sprite != null ? size / sprite.bounds.size.x : size);
            dot.sprite = sprite;
            dot.sharedMaterial = material;
            dot.sortingOrder = order;
            return dot;
        }
    }
}

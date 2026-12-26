using System.Collections;
using System.Collections.Generic;
using ReflecBeatSimulator.Core;
using ReflecBeatSimulator.UI;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Maps normalized playfield coordinates to world space and builds the visual framing.</summary>
    public sealed class PlayfieldRenderer : MonoBehaviour
    {
        [Header("Playfield Geometry")]
        [SerializeField] private float _width = 10f;
        [SerializeField] private float _judgmentLineY = -3.4f;
        [SerializeField] private float _spawnY = 5f;
        [Tooltip("The walls and the background go down to here. It is below the screen, so that the line does not look like the floor.")]
        [SerializeField] private float _bottomY = -5.5f;
        [SerializeField] private float _noteWorldWidth = 0.75f;

        [Header("Top Targets")]
        [SerializeField] private float _topJudgmentLineY = -1.6f;
        [SerializeField] private float _topSpawnY = 5f;
        [SerializeField] private float _topCircleRadius = 0.6f;

        [Header("Rival side, in a duel")]
        [SerializeField] private float _rivalLineY = 4.3f;
        [SerializeField] private float _rivalCircleY = 3.1f;
        [SerializeField] private float _rivalCircleRadius = 0.42f;

        [Header("Tablet: a narrow playfield, so that the notes have a longer way to go")]
        [SerializeField] private float _tabletWidth = 7f;
        [SerializeField] private float _tabletNoteWorldWidth = 0.6f;
        [SerializeField] private float _tabletTopCircleRadius = 0.45f;
        [SerializeField] private float _tabletRivalCircleRadius = 0.33f;

        [Header("Visuals")]
        [SerializeField] private float _lineWidth = 0.07f;
        [SerializeField] private float _frameWidth = 0.05f;

        public float JudgmentLineY => _judgmentLineY;
        /// <summary>World height of the lower end of the walls.</summary>
        public float BottomY => _bottomY;
        public float TopJudgmentLineY => _topJudgmentLineY;
        /// <summary>World height of the rival's line.</summary>
        public float RivalLineY => _rivalLineY;
        /// <summary>World height of the rival's circles.</summary>
        public float RivalCircleY => _rivalCircleY;
        /// <summary>Size of a rival circle, as a fraction of the size of a player circle.</summary>
        public float RivalCircleScale => _rivalCircleRadius / _topCircleRadius;
        /// <summary>True if the rival has a line and circles on the screen.</summary>
        public bool HasRivalSide { get; private set; }
        /// <summary>Opacity of the rival when it is dim.</summary>
        public const float DimOpacity = 0.3f;
        /// <summary>Opacity of the notes, the line, and the circles of the rival.</summary>
        public float RivalOpacity { get; private set; } = 1f;
        /// <summary>World width of a note on the line.</summary>
        public float NoteWorldWidth => _noteWorldWidth;
        /// <summary>World distance between the two walls.</summary>
        public float Width => _width;
        /// <summary>World radius of a player circle.</summary>
        public float TopCircleRadius => _topCircleRadius;

        private readonly List<LineRenderer> _topCircleRenderers = new List<LineRenderer>();
        private readonly Dictionary<LineRenderer, Coroutine> _activeFlashes = new Dictionary<LineRenderer, Coroutine>();
        private LineRenderer _judgmentLineRenderer;
        private LineRenderer _judgmentGlowRenderer;
        private readonly List<LineRenderer> _rivalCircleRenderers = new List<LineRenderer>();
        private LineRenderer _rivalLineRenderer;
        private WallSparks _wallSparks;
        private HitBurst _hitBurst;
        private LineRenderer _rivalGlowRenderer;

        private float PlayerSpawnY => HasRivalSide ? _rivalLineY : _spawnY;

        /// <summary>
        /// A screen with a larger ratio of width to height than this is a phone. The song menu has the same limit:
        /// its canvas is 1920 units wide.
        /// </summary>
        public const float MaxTabletAspect = 1920f / ChartSelectLayout.MinTabletHeight;

        /// <summary>
        /// Makes the playfield narrow and the notes smaller on a tablet. A phone keeps the wide playfield, because
        /// small notes are hard to touch there. Call this before the lines and the notes are made.
        /// </summary>
        /// <param name="screenWidth">Width of the screen in pixels.</param>
        /// <param name="screenHeight">Height of the screen in pixels.</param>
        public void UseSizeForScreen(int screenWidth, int screenHeight)
        {
            // The game is always in landscape, but a device can report the sides before it turns the screen.
            float aspect = Mathf.Max(screenWidth, screenHeight) / (float)Mathf.Max(1, Mathf.Min(screenWidth, screenHeight));
            if (aspect > MaxTabletAspect)
                return;

            _width = _tabletWidth;
            _noteWorldWidth = _tabletNoteWorldWidth;
            _topCircleRadius = _tabletTopCircleRadius;
            _rivalCircleRadius = _tabletRivalCircleRadius;
        }

        private void Awake()
        {
            UseSizeForScreen(Screen.width, Screen.height);
            CreateBackground();
            CreateFrame();
            CreateJudgmentLine();
            CreateTopCircles();
        }

        /// <summary>
        /// Shows the line and the circles of the rival. Player notes then start at the rival's line.
        /// Call this before the first note is made.
        /// </summary>
        /// <param name="dim">True for weak colors and no flashes.</param>
        public void ShowRivalSide(bool dim = false)
        {
            if (HasRivalSide)
                return;

            HasRivalSide = true;
            RivalOpacity = dim ? DimOpacity : 1f;
            _rivalGlowRenderer = CreateLine("RivalLineGlow", _rivalLineY, 0.05f, _lineWidth * 4f, AsRival(DefaultVisualTheme.RivalLineGlow));
            _rivalLineRenderer = CreateLine("RivalLine", _rivalLineY, 0f, _lineWidth, AsRival(DefaultVisualTheme.Rival));
            for (int zone = 0; zone < 3; zone++)
                _rivalCircleRenderers.Add(CreateCircle($"RivalCircle{zone}", GetRivalCirclePosition(zone), _rivalCircleRadius, AsRival(DefaultVisualTheme.RivalCircle)));
        }

        /// <summary>Returns a color with the opacity of the rival.</summary>
        public Color AsRival(Color color)
        {
            color.a *= RivalOpacity;
            return color;
        }

        /// <summary>Returns the world position of a rival circle.</summary>
        public Vector3 GetRivalCirclePosition(int zone)
        {
            return new Vector3((GetZoneX(zone) - 0.5f) * _width, _rivalCircleY, 0f);
        }

        /// <summary>Briefly flashes the rival's line, or a rival circle for a circle note.</summary>
        /// <param name="note">The rival note that was hit.</param>
        public void FlashRivalHit(Note note)
        {
            // A flash would take the eye away from the player's notes.
            if (!HasRivalSide || RivalOpacity < 1f)
                return;

            if (note.Type == NoteType.Top)
            {
                if (note.Zone >= 0 && note.Zone < _rivalCircleRenderers.Count)
                    FlashRenderer(_rivalCircleRenderers[note.Zone], DefaultVisualTheme.RivalCircle, DefaultVisualTheme.BounceFlash, 0.1f);
                return;
            }

            FlashRivalLine(DefaultVisualTheme.BounceFlash);
        }

        /// <summary>Shows a spark on a side wall.</summary>
        /// <param name="worldY">World Y of the spark.</param>
        /// <param name="rightWall">True for the right wall.</param>
        /// <param name="color">Color of the spark.</param>
        /// <param name="songTime">Song time now, in seconds.</param>
        /// <param name="material">The material for the lines.</param>
        public void PlayWallSpark(float worldY, bool rightWall, Color color, double songTime, Material material)
        {
            if (_wallSparks == null)
                _wallSparks = WallSparks.Create(transform, material);

            Vector3 position = GetWorldPosition(rightWall ? 1f : 0f);
            position.y = worldY;
            _wallSparks.Play(position, rightWall, color, songTime);
        }

        /// <summary>Shows a burst of light at the place of a hit. A miss has no burst.</summary>
        /// <param name="position">World position of the hit.</param>
        /// <param name="color">Color of the burst.</param>
        /// <param name="grade">Grade of the hit. A better grade makes a larger burst.</param>
        public void PlayHitBurst(Vector3 position, Color color, Judgment grade)
        {
            if (_hitBurst == null)
                _hitBurst = HitBurst.Create(transform);

            _hitBurst.Play(position, color, grade);
        }

        /// <summary>Moves the hit bursts. Call it one time in each frame, after the judgments.</summary>
        /// <param name="songTime">Song time now, in seconds.</param>
        public void UpdateHitBursts(double songTime)
        {
            if (_hitBurst != null)
                _hitBurst.UpdateBursts(songTime);
        }

        /// <summary>Removes the hit bursts.</summary>
        public void StopHitBursts()
        {
            if (_hitBurst != null)
                _hitBurst.Stop();
        }

        /// <summary>Moves the sparks on the side walls. Call it one time in each frame.</summary>
        /// <param name="songTime">Song time now, in seconds.</param>
        public void UpdateWallSparks(double songTime)
        {
            if (_wallSparks != null)
                _wallSparks.UpdateSparks(songTime);
        }

        /// <summary>Removes the sparks from the side walls.</summary>
        public void StopWallSparks()
        {
            if (_wallSparks != null)
                _wallSparks.Stop();
        }

        /// <summary>Briefly flashes the rival's line, but not if the rival is dim.</summary>
        /// <param name="flash">The color of the flash.</param>
        public void FlashRivalLine(Color flash)
        {
            if (!HasRivalSide || RivalOpacity < 1f)
                return;

            FlashRenderer(_rivalLineRenderer, DefaultVisualTheme.Rival, flash, 0.1f);
            FlashRenderer(_rivalGlowRenderer, DefaultVisualTheme.RivalLineGlow, new Color(flash.r, flash.g, flash.b, 0.5f), 0.1f);
        }

        /// <summary>Returns the world position on the main judgment line for a normalized X.</summary>
        public Vector3 GetWorldPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _judgmentLineY, 0f);
        }

        /// <summary>Returns the spawn position above the main judgment line for a normalized X.</summary>
        public Vector3 GetSpawnPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, PlayerSpawnY, 0f);
        }

        /// <summary>Returns the rival spawn position at the main judgment line for a normalized X.</summary>
        public Vector3 GetRivalSpawnPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _judgmentLineY, 0f);
        }

        /// <summary>Returns the rival target position above the main judgment line for a normalized X.</summary>
        public Vector3 GetRivalTargetPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, PlayerSpawnY, 0f);
        }

        /// <summary>Returns the world position of the top target circle for the given zone.</summary>
        public Vector3 GetTopWorldPosition(int zone)
        {
            return new Vector3((GetZoneX(zone) - 0.5f) * _width, _topJudgmentLineY, 0f);
        }

        /// <summary>Returns the spawn position above the top target circle for the given zone.</summary>
        public Vector3 GetTopSpawnPosition(int zone)
        {
            return new Vector3((GetZoneX(zone) - 0.5f) * _width, HasRivalSide ? _rivalLineY : _topSpawnY, 0f);
        }

        /// <summary>
        /// Maps a screen-pixel position to playfield-normalized X (0–1 on the judgment line).
        /// Uses the camera's world projection so aspect ratio does not break hit detection.
        /// </summary>
        public float ScreenToNormalizedX(Vector2 screenPosition, Camera camera)
        {
            if (camera == null)
                camera = Camera.main;

            if (camera == null || _width <= 0f)
                return Mathf.Clamp01(screenPosition.x / Mathf.Max(1f, Screen.width));

            float depth = Mathf.Abs(camera.transform.position.z);
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            return Mathf.Clamp01(world.x / _width + 0.5f);
        }

        /// <summary>Returns the layer that a screen-pixel position is on.</summary>
        public TouchLayer ScreenToLayer(Vector2 screenPosition, Camera camera)
        {
            if (camera == null)
                camera = Camera.main;

            if (camera == null)
                return TouchLayer.Any;

            float depth = Mathf.Abs(camera.transform.position.z);
            return LayerAt(camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth)).y);
        }

        /// <summary>Returns the layer at a world height. The border is halfway between the line and the circles.</summary>
        public TouchLayer LayerAt(float worldY)
        {
            return worldY > (_judgmentLineY + _topJudgmentLineY) * 0.5f ? TouchLayer.Circles : TouchLayer.Line;
        }

        /// <summary>Returns the normalized X position for a top-note zone (0=left, 1=center, 2=right).</summary>
        public static float GetZoneX(int zone)
        {
            return zone switch
            {
                0 => 1f / 6f,
                2 => 5f / 6f,
                _ => 0.5f
            };
        }

        /// <summary>Briefly flashes the main judgment line with the judgment color.</summary>
        public void FlashJudgmentLine(Judgment grade)
        {
            Color flash = DefaultVisualTheme.ColorForGrade(grade);
            if (_judgmentLineRenderer != null)
                FlashRenderer(_judgmentLineRenderer, DefaultVisualTheme.JudgmentLine, flash, 0.1f);
            if (_judgmentGlowRenderer != null)
                FlashRenderer(_judgmentGlowRenderer, DefaultVisualTheme.JudgmentLineGlow, new Color(flash.r, flash.g, flash.b, 0.5f), 0.1f);
        }

        /// <summary>Briefly flashes the top target circle for the given zone with the judgment color.</summary>
        public void FlashTopCircle(int zone, Judgment grade)
        {
            if (zone < 0 || zone >= _topCircleRenderers.Count)
                return;

            LineRenderer circle = _topCircleRenderers[zone];
            if (circle != null)
                FlashRenderer(circle, DefaultVisualTheme.TopCircle, DefaultVisualTheme.ColorForGrade(grade), 0.1f);
        }

        private Coroutine FlashRenderer(LineRenderer renderer, Color baseColor, Color flashColor, float duration)
        {
            if (_activeFlashes.TryGetValue(renderer, out Coroutine old) && old != null)
                StopCoroutine(old);

            IEnumerator routine = FlashRendererCoroutine(renderer, baseColor, flashColor, duration);
            Coroutine coroutine = StartCoroutine(routine);
            _activeFlashes[renderer] = coroutine;
            return coroutine;
        }

        private System.Collections.IEnumerator FlashRendererCoroutine(LineRenderer renderer, Color baseColor, Color flashColor, float duration)
        {
            renderer.startColor = flashColor;
            renderer.endColor = flashColor;

            // Show the full color for one frame, so that a slow frame cannot hide the flash.
            yield return null;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                renderer.startColor = Color.Lerp(flashColor, baseColor, t);
                renderer.endColor = Color.Lerp(flashColor, baseColor, t);
                yield return null;
            }

            renderer.startColor = baseColor;
            renderer.endColor = baseColor;
            _activeFlashes.Remove(renderer);
        }

        private void CreateBackground()
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "PlayfieldBackground";
            panel.transform.SetParent(transform, false);
            float top = _spawnY + 1.2f;
            panel.transform.localPosition = new Vector3(0f, (top + _bottomY) * 0.5f, 1f);
            panel.transform.localScale = new Vector3(_width, top - _bottomY, 1f);

            if (Application.isPlaying)
                Destroy(panel.GetComponent<Collider>());
            else
                DestroyImmediate(panel.GetComponent<Collider>());

            Material material = CreateSpriteMaterial();
            if (material == null)
                return;

            material.color = DefaultVisualTheme.PlayfieldBackground;
            var panelRenderer = panel.GetComponent<Renderer>();
            panelRenderer.material = material;
            // Behind the note trails, which use sorting order -1.
            panelRenderer.sortingOrder = -10;
        }

        /// <summary>The two walls that notes bounce off. They continue below the judgment line.</summary>
        private void CreateFrame()
        {
            float half = _width * 0.5f;
            float top = _spawnY + 0.5f;
            CreateFrameSegment("WallLeft", new Vector3(-half, _bottomY, 0.2f), new Vector3(-half, top, 0.2f), _frameWidth, DefaultVisualTheme.Wall);
            CreateFrameSegment("WallRight", new Vector3(half, _bottomY, 0.2f), new Vector3(half, top, 0.2f), _frameWidth, DefaultVisualTheme.Wall);
        }

        private LineRenderer CreateFrameSegment(string name, Vector3 start, Vector3 end, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var renderer = go.AddComponent<LineRenderer>();
            renderer.positionCount = 2;
            renderer.startWidth = width;
            renderer.endWidth = width;
            renderer.useWorldSpace = true;
            renderer.material = CreateSpriteMaterial();
            renderer.startColor = color;
            renderer.endColor = color;
            renderer.SetPosition(0, start);
            renderer.SetPosition(1, end);
            return renderer;
        }

        private void CreateJudgmentLine()
        {
            _judgmentGlowRenderer = CreateLine("JudgmentLineGlow", _judgmentLineY, 0.05f, _lineWidth * 4f, DefaultVisualTheme.JudgmentLineGlow);
            _judgmentLineRenderer = CreateLine("JudgmentLine", _judgmentLineY, 0f, _lineWidth, DefaultVisualTheme.JudgmentLine);
        }

        private void CreateTopCircles()
        {
            for (int zone = 0; zone < 3; zone++)
                _topCircleRenderers.Add(CreateCircle($"TopCircle{zone}", GetTopWorldPosition(zone), _topCircleRadius, DefaultVisualTheme.TopCircle));
        }

        /// <summary>Makes a horizontal line from wall to wall.</summary>
        private LineRenderer CreateLine(string name, float y, float z, float width, Color color)
        {
            float half = _width * 0.5f;
            return CreateFrameSegment(name, new Vector3(-half, y, z), new Vector3(half, y, z), width, color);
        }

        private LineRenderer CreateCircle(string name, Vector3 center, float radius, Color color)
        {
            var circleGo = new GameObject(name);
            circleGo.transform.SetParent(transform, false);

            var lineRenderer = circleGo.AddComponent<LineRenderer>();
            lineRenderer.positionCount = 64;
            lineRenderer.startWidth = _frameWidth;
            lineRenderer.endWidth = _frameWidth;
            lineRenderer.useWorldSpace = true;
            lineRenderer.loop = true;
            lineRenderer.material = CreateSpriteMaterial();
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;

            for (int i = 0; i < lineRenderer.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / lineRenderer.positionCount;
                lineRenderer.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }

            return lineRenderer;
        }

        private Material CreateSpriteMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("PlayfieldRenderer: Sprites/Default shader not found.");
                return null;
            }

            return new Material(shader);
        }
    }
}

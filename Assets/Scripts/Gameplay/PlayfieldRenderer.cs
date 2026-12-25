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

        [Header("Visuals")]
        [SerializeField] private float _lineWidth = 0.07f;
        [SerializeField] private float _frameWidth = 0.05f;

        public float JudgmentLineY => _judgmentLineY;
        /// <summary>World height of the lower end of the walls.</summary>
        public float BottomY => _bottomY;
        public float TopJudgmentLineY => _topJudgmentLineY;
        public float NoteWorldWidth => _noteWorldWidth;
        public float Width => _width;

        private readonly List<LineRenderer> _topCircleRenderers = new List<LineRenderer>();
        private readonly Dictionary<LineRenderer, Coroutine> _activeFlashes = new Dictionary<LineRenderer, Coroutine>();
        private LineRenderer _judgmentLineRenderer;
        private LineRenderer _judgmentGlowRenderer;

        private void Awake()
        {
            CreateBackground();
            CreateFrame();
            CreateJudgmentLine();
            CreateTopCircles();
        }

        /// <summary>Returns the world position on the main judgment line for a normalized X.</summary>
        public Vector3 GetWorldPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _judgmentLineY, 0f);
        }

        /// <summary>Returns the spawn position above the main judgment line for a normalized X.</summary>
        public Vector3 GetSpawnPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _spawnY, 0f);
        }

        /// <summary>Returns the rival spawn position at the main judgment line for a normalized X.</summary>
        public Vector3 GetRivalSpawnPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _judgmentLineY, 0f);
        }

        /// <summary>Returns the rival target position above the main judgment line for a normalized X.</summary>
        public Vector3 GetRivalTargetPosition(float normalizedX)
        {
            return new Vector3((normalizedX - 0.5f) * _width, _spawnY, 0f);
        }

        /// <summary>Returns the world position of the top target circle for the given zone.</summary>
        public Vector3 GetTopWorldPosition(int zone)
        {
            return new Vector3((GetZoneX(zone) - 0.5f) * _width, _topJudgmentLineY, 0f);
        }

        /// <summary>Returns the spawn position above the top target circle for the given zone.</summary>
        public Vector3 GetTopSpawnPosition(int zone)
        {
            return new Vector3((GetZoneX(zone) - 0.5f) * _width, _topSpawnY, 0f);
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

        private void CreateFrameSegment(string name, Vector3 start, Vector3 end, float width, Color color)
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
        }

        private void CreateJudgmentLine()
        {
            var glowGo = new GameObject("JudgmentLineGlow");
            glowGo.transform.SetParent(transform, false);
            _judgmentGlowRenderer = glowGo.AddComponent<LineRenderer>();
            _judgmentGlowRenderer.positionCount = 2;
            _judgmentGlowRenderer.startWidth = _lineWidth * 4f;
            _judgmentGlowRenderer.endWidth = _lineWidth * 4f;
            _judgmentGlowRenderer.useWorldSpace = true;
            _judgmentGlowRenderer.material = CreateSpriteMaterial();
            _judgmentGlowRenderer.startColor = DefaultVisualTheme.JudgmentLineGlow;
            _judgmentGlowRenderer.endColor = DefaultVisualTheme.JudgmentLineGlow;
            _judgmentGlowRenderer.SetPosition(0, new Vector3(-_width * 0.5f, _judgmentLineY, 0.05f));
            _judgmentGlowRenderer.SetPosition(1, new Vector3(_width * 0.5f, _judgmentLineY, 0.05f));

            var lineGo = new GameObject("JudgmentLine");
            lineGo.transform.SetParent(transform, false);
            _judgmentLineRenderer = lineGo.AddComponent<LineRenderer>();
            _judgmentLineRenderer.positionCount = 2;
            _judgmentLineRenderer.startWidth = _lineWidth;
            _judgmentLineRenderer.endWidth = _lineWidth;
            _judgmentLineRenderer.useWorldSpace = true;
            _judgmentLineRenderer.material = CreateSpriteMaterial();
            _judgmentLineRenderer.startColor = DefaultVisualTheme.JudgmentLine;
            _judgmentLineRenderer.endColor = DefaultVisualTheme.JudgmentLine;
            _judgmentLineRenderer.SetPosition(0, new Vector3(-_width * 0.5f, _judgmentLineY, 0f));
            _judgmentLineRenderer.SetPosition(1, new Vector3(_width * 0.5f, _judgmentLineY, 0f));
        }

        private void CreateTopCircles()
        {
            for (int zone = 0; zone < 3; zone++)
            {
                Vector3 center = GetTopWorldPosition(zone);
                var circleGo = new GameObject($"TopCircle{zone}");
                circleGo.transform.SetParent(transform, false);

                var lineRenderer = circleGo.AddComponent<LineRenderer>();
                lineRenderer.positionCount = 64;
                lineRenderer.startWidth = _frameWidth;
                lineRenderer.endWidth = _frameWidth;
                lineRenderer.useWorldSpace = true;
                lineRenderer.loop = true;
                lineRenderer.material = CreateSpriteMaterial();
                lineRenderer.startColor = DefaultVisualTheme.TopCircle;
                lineRenderer.endColor = DefaultVisualTheme.TopCircle;

                for (int i = 0; i < lineRenderer.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2f / lineRenderer.positionCount;
                    Vector3 point = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _topCircleRadius;
                    lineRenderer.SetPosition(i, point);
                }

                _topCircleRenderers.Add(lineRenderer);
            }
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

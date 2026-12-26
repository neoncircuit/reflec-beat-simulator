using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// A flash, a beam of light, and short rays at the place of a hit. The beam goes up, so that the player can
    /// see the hit above the finger. A better grade makes a larger burst.
    /// This is visual only. The song time moves the bursts, so they stop during a pause.
    /// </summary>
    public sealed class HitBurst : MonoBehaviour
    {
        /// <summary>Time that a burst is on the screen, in seconds.</summary>
        public const double DurationSec = 0.36;

        private const int PoolSize = 8;
        private const int RayCount = 8;
        // The white center of the flash is shorter than the burst.
        private const float FlashPart = 0.45f;
        // The beam is behind the notes, and the flash is in front of them. See NoteObject.FirstOrder.
        private const int BeamOrder = 1;
        private const int FlashOrder = 301;

        private Burst[] _bursts;
        private Sprite _glowSprite;
        private Sprite _beamSprite;
        private int _next;

        private sealed class Burst
        {
            public SpriteRenderer Glow;
            public SpriteRenderer Flash;
            public SpriteRenderer Beam;
            public SpriteRenderer BeamCenter;
            public SpriteRenderer[] Rays;
            public Vector3 Position;
            public Color Color;
            public float Size;
            public double StartSec;
            public bool IsNew;
            public bool IsActive;
        }

        /// <summary>Makes the bursts. None is on the screen until <see cref="Play"/>.</summary>
        /// <param name="parent">The object that owns the bursts.</param>
        public static HitBurst Create(Transform parent)
        {
            var bursts = new GameObject("HitBurst").AddComponent<HitBurst>();
            bursts.transform.SetParent(parent, false);
            bursts._glowSprite = CreateSprite(128, 128, new Vector2(0.5f, 0.5f), GlowAlpha);
            bursts._beamSprite = CreateSprite(32, 128, new Vector2(0.5f, 0f), BeamAlpha);
            bursts._bursts = new Burst[PoolSize];
            for (int i = 0; i < PoolSize; i++)
                bursts._bursts[i] = bursts.CreateBurst();

            return bursts;
        }

        /// <summary>Returns the size of a burst: 1 for JUST, less for the other grades, and 0 for a miss.</summary>
        public static float SizeForGrade(Judgment grade)
        {
            switch (grade)
            {
                case Judgment.Just: return 1f;
                case Judgment.Great: return 0.75f;
                case Judgment.Good: return 0.55f;
                default: return 0f;
            }
        }

        /// <summary>Starts a burst at the next <see cref="UpdateBursts"/>. A miss has no burst.</summary>
        /// <param name="position">World position of the hit.</param>
        /// <param name="color">Color of the burst.</param>
        /// <param name="grade">Grade of the hit.</param>
        public void Play(Vector3 position, Color color, Judgment grade)
        {
            float size = SizeForGrade(grade);
            if (size <= 0f)
                return;

            Burst burst = _bursts[_next];
            _next = (_next + 1) % _bursts.Length;
            burst.Position = position;
            burst.Color = color;
            burst.Size = size;
            burst.IsNew = true;
            burst.IsActive = true;
        }

        /// <summary>Moves the bursts, and removes those that are complete.</summary>
        /// <param name="songTime">Song time now, in seconds.</param>
        public void UpdateBursts(double songTime)
        {
            foreach (Burst burst in _bursts)
            {
                if (!burst.IsActive)
                    continue;

                if (burst.IsNew)
                {
                    burst.StartSec = songTime;
                    burst.IsNew = false;
                }

                float progress = (float)((songTime - burst.StartSec) / DurationSec);
                if (progress >= 1f)
                    Hide(burst);
                else
                    Draw(burst, Mathf.Max(0f, progress));
            }
        }

        /// <summary>Removes all bursts from the screen.</summary>
        public void Stop()
        {
            foreach (Burst burst in _bursts)
                Hide(burst);
        }

        private void OnDestroy()
        {
            foreach (Sprite sprite in new[] { _glowSprite, _beamSprite })
            {
                if (sprite == null)
                    continue;

                Destroy(sprite.texture);
                Destroy(sprite);
            }
        }

        private static void Draw(Burst burst, float progress)
        {
            float size = burst.Size;
            float fade = 1f - progress;
            // Fast at first, and then slow.
            float distance = 1f - fade * fade;
            float flash = Mathf.Max(0f, 1f - progress / FlashPart);

            Place(burst.Glow, burst.Position, 3.6f * size, 3.6f * size, burst.Color, 0.9f * fade);
            Place(burst.Flash, burst.Position, 2.2f * size, 2.2f * size, Color.white, 1.2f * flash);
            Place(burst.Beam, burst.Position, Mathf.Lerp(1.5f, 0.5f, distance) * size, 4.6f * size, burst.Color, 0.85f * fade);
            Place(burst.BeamCenter, burst.Position, Mathf.Lerp(0.6f, 0.1f, distance) * size, 3.8f * size, Color.white, 0.9f * fade);

            Color rayColor = Color.Lerp(burst.Color, Color.white, 0.4f);
            for (int i = 0; i < burst.Rays.Length; i++)
            {
                Quaternion rotation = RayRotation(i);
                Vector3 position = burst.Position + rotation * Vector3.right * (Mathf.Lerp(0.5f, 1.45f, distance) * size);
                burst.Rays[i].transform.localRotation = rotation;
                Place(burst.Rays[i], position, 0.75f * size, 0.16f * size, rayColor, 1.6f * fade);
            }
        }

        private static Quaternion RayRotation(int index)
        {
            // No ray is on the beam or on the line.
            return Quaternion.Euler(0f, 0f, (index + 0.5f) * 360f / RayCount);
        }

        private static void Place(SpriteRenderer part, Vector3 position, float width, float height, Color color, float alpha)
        {
            Vector3 spriteSize = part.sprite.bounds.size;
            part.enabled = true;
            part.transform.position = position;
            part.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
            color.a = Mathf.Clamp01(alpha);
            part.color = color;
        }

        private static void Hide(Burst burst)
        {
            burst.IsActive = false;
            burst.Glow.enabled = false;
            burst.Flash.enabled = false;
            burst.Beam.enabled = false;
            burst.BeamCenter.enabled = false;
            foreach (SpriteRenderer ray in burst.Rays)
                ray.enabled = false;
        }

        private Burst CreateBurst()
        {
            var burst = new Burst
            {
                Glow = CreatePart("Glow", _glowSprite, FlashOrder),
                Flash = CreatePart("Flash", _glowSprite, FlashOrder + 1),
                Beam = CreatePart("Beam", _beamSprite, BeamOrder),
                BeamCenter = CreatePart("BeamCenter", _beamSprite, BeamOrder),
                Rays = new SpriteRenderer[RayCount]
            };
            for (int i = 0; i < RayCount; i++)
                burst.Rays[i] = CreatePart("Ray", _glowSprite, FlashOrder + 2);

            return burst;
        }

        private SpriteRenderer CreatePart(string partName, Sprite sprite, int order)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = order;
            part.enabled = false;
            return part;
        }

        /// <summary>Makes a white sprite. The function gives the opacity at x (-1 to 1) and y (0 to 1).</summary>
        private static Sprite CreateSprite(int width, int height, Vector2 pivot, System.Func<float, float, float> alpha)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float opacity = alpha((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(opacity * 255f));
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, width, 0, SpriteMeshType.FullRect);
        }

        private static float GlowAlpha(float x, float y)
        {
            float vertical = y * 2f - 1f;
            return Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + vertical * vertical)), 1.6f);
        }

        private static float BeamAlpha(float x, float y)
        {
            return Mathf.Pow(1f - Mathf.Abs(x), 1.3f) * Mathf.Pow(1f - y, 1.2f);
        }
    }
}

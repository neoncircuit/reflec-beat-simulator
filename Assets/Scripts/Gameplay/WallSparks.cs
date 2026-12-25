using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// Short sparks at the places where a note or a Just Reflect shot hits a side wall.
    /// This is visual only. The song time moves the sparks, so they stop during a pause.
    /// </summary>
    public sealed class WallSparks : MonoBehaviour
    {
        /// <summary>Time that a spark is on the screen, in seconds.</summary>
        public const double DurationSec = 0.25;

        private const int PoolSize = 8;
        private const int RayCount = 5;
        private const float RaySpreadDegrees = 65f;
        // Behind the notes. See NoteObject.FirstOrder.
        private const int SortingOrder = 1;

        private Spark[] _sparks;
        private int _next;

        private sealed class Spark
        {
            public LineRenderer Wall;
            public LineRenderer[] Rays;
            public Vector3 Position;
            public float Inward;
            public Color Color;
            public double StartSec;
            public bool IsActive;
        }

        /// <summary>Makes the sparks. None is on the screen until <see cref="Play"/>.</summary>
        /// <param name="parent">The object that owns the sparks.</param>
        /// <param name="material">The material for the lines.</param>
        public static WallSparks Create(Transform parent, Material material)
        {
            var sparks = new GameObject("WallSparks").AddComponent<WallSparks>();
            sparks.transform.SetParent(parent, false);
            sparks._sparks = new Spark[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var spark = new Spark { Wall = sparks.CreateLine("Wall", material), Rays = new LineRenderer[RayCount] };
                for (int ray = 0; ray < RayCount; ray++)
                    spark.Rays[ray] = sparks.CreateLine("Ray", material);
                sparks._sparks[i] = spark;
            }

            return sparks;
        }

        /// <summary>Starts a spark.</summary>
        /// <param name="position">World position on the wall.</param>
        /// <param name="rightWall">True for the right wall. The rays go to the inner side.</param>
        /// <param name="color">Color of the spark.</param>
        /// <param name="songTime">Song time now, in seconds.</param>
        public void Play(Vector3 position, bool rightWall, Color color, double songTime)
        {
            Spark spark = _sparks[_next];
            _next = (_next + 1) % _sparks.Length;
            spark.Position = position;
            spark.Inward = rightWall ? -1f : 1f;
            spark.Color = color;
            spark.StartSec = songTime;
            spark.IsActive = true;
            Draw(spark, 0f);
        }

        /// <summary>Moves the sparks, and removes those that are complete.</summary>
        /// <param name="songTime">Song time now, in seconds.</param>
        public void UpdateSparks(double songTime)
        {
            foreach (Spark spark in _sparks)
            {
                if (!spark.IsActive)
                    continue;

                float progress = (float)((songTime - spark.StartSec) / DurationSec);
                if (progress >= 1f)
                    Hide(spark);
                else
                    Draw(spark, Mathf.Max(0f, progress));
            }
        }

        /// <summary>Removes all sparks from the screen.</summary>
        public void Stop()
        {
            foreach (Spark spark in _sparks)
                Hide(spark);
        }

        private static void Draw(Spark spark, float progress)
        {
            Color color = spark.Color;
            color.a *= 1f - progress;
            // Fast at first, and then slow.
            float distance = 1f - (1f - progress) * (1f - progress);

            Vector3 half = Vector3.up * Mathf.Lerp(0.3f, 0.75f, distance);
            DrawLine(spark.Wall, spark.Position - half, spark.Position + half, color, 0.14f, 0.14f);

            for (int i = 0; i < spark.Rays.Length; i++)
            {
                float angle = Mathf.Lerp(-RaySpreadDegrees, RaySpreadDegrees, i / (spark.Rays.Length - 1f)) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle) * spark.Inward, Mathf.Sin(angle), 0f);
                Vector3 from = spark.Position + direction * Mathf.Lerp(0.25f, 0.8f, distance);
                Vector3 to = spark.Position + direction * Mathf.Lerp(0.5f, 1.15f, distance);
                DrawLine(spark.Rays[i], from, to, color, 0.09f, 0.02f);
            }
        }

        private static void DrawLine(LineRenderer line, Vector3 from, Vector3 to, Color color, float startWidth, float endWidth)
        {
            line.enabled = true;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startColor = color;
            line.endColor = color;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
        }

        private static void Hide(Spark spark)
        {
            spark.IsActive = false;
            spark.Wall.enabled = false;
            foreach (LineRenderer ray in spark.Rays)
                ray.enabled = false;
        }

        private LineRenderer CreateLine(string lineName, Material material)
        {
            var line = new GameObject(lineName).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sortingOrder = SortingOrder;
            line.enabled = false;
            return line;
        }
    }
}

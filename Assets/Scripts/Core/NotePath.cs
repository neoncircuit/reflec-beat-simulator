using System;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// The sideways motion of a note on its way to the target. A note moves like a puck in air hockey:
    /// in a straight line, at a constant speed, and it reflects off the side walls.
    /// This is visual only. It does not change where or when a note must be hit.
    /// </summary>
    public readonly struct NotePath : IEquatable<NotePath>
    {
        /// <summary>Distance from the edge of the playfield to the center of a note that touches the wall.</summary>
        public const float WallMargin = 0.0375f;

        /// <summary>Normalized X at the start of the path.</summary>
        public float StartX { get; }

        /// <summary>Normalized X at the target.</summary>
        public float EndX { get; }

        /// <summary>Number of times that the note reflects off a wall.</summary>
        public int WallHits { get; }

        /// <summary>True if the note reflects off the right wall first.</summary>
        public bool RightWallFirst { get; }

        /// <summary>Makes a path.</summary>
        /// <param name="startX">Normalized X at the start.</param>
        /// <param name="endX">Normalized X at the target.</param>
        /// <param name="wallHits">Number of walls that the note hits. The walls alternate.</param>
        /// <param name="rightWallFirst">True to hit the right wall first. Not used if there are no hits.</param>
        public NotePath(float startX, float endX, int wallHits = 0, bool rightWallFirst = false)
        {
            StartX = startX;
            EndX = endX;
            WallHits = Math.Max(0, wallHits);
            RightWallFirst = rightWallFirst;
        }

        /// <summary>Returns a path that does not move sideways.</summary>
        public static NotePath Straight(float x) => new NotePath(x, x);

        /// <summary>Length of the sideways motion, in widths of the playfield.</summary>
        public float Length
        {
            get
            {
                float length = 0f;
                float from = StartX;
                for (int i = 0; i < WallHits; i++)
                {
                    length += Math.Abs(WallX(i) - from);
                    from = WallX(i);
                }

                return length + Math.Abs(EndX - from);
            }
        }

        /// <summary>Returns the normalized X at a point of the path.</summary>
        /// <param name="progress">0 at the start, 1 at the target.</param>
        public float At(float progress) => Follow(progress, out _);

        /// <summary>Returns the number of walls that the note has hit so far.</summary>
        /// <param name="progress">0 at the start, 1 at the target.</param>
        public int WallHitsAt(float progress)
        {
            Follow(progress, out int hits);
            return hits;
        }

        /// <summary>Returns the point of the path, 0 to 1, where the note hits a wall.</summary>
        /// <param name="index">0 for the first wall.</param>
        public float WallProgress(int index)
        {
            if (index < 0 || index >= WallHits)
                throw new ArgumentOutOfRangeException(nameof(index));

            float length = Math.Abs(WallX(0) - StartX);
            for (int i = 1; i <= index; i++)
                length += Math.Abs(WallX(i) - WallX(i - 1));
            return length / Length;
        }

        /// <summary>Returns true if a wall that the note hits is the right one.</summary>
        /// <param name="index">0 for the first wall.</param>
        public bool IsRightWall(int index) => RightWallFirst == (index % 2 == 0);

        private float Follow(float progress, out int hits)
        {
            hits = WallHits;
            if (progress >= 1f)
                return EndX;

            float left = Length * Math.Max(0f, progress);
            float from = StartX;
            for (int i = 0; i < WallHits; i++)
            {
                float toWall = WallX(i) - from;
                if (left < Math.Abs(toWall))
                {
                    hits = i;
                    return from + Math.Sign(toWall) * left;
                }

                left -= Math.Abs(toWall);
                from = WallX(i);
            }

            return from + Math.Sign(EndX - from) * left;
        }

        private float WallX(int index) => IsRightWall(index) ? 1f - WallMargin : WallMargin;

        /// <inheritdoc/>
        public bool Equals(NotePath other) =>
            StartX.Equals(other.StartX) && EndX.Equals(other.EndX) && WallHits == other.WallHits && RightWallFirst == other.RightWallFirst;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is NotePath other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => (StartX, EndX, WallHits, RightWallFirst).GetHashCode();
    }
}

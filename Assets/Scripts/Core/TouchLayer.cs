namespace ReflecBeatSimulator.Core
{
    /// <summary>The part of the playfield that a touch is on.</summary>
    public enum TouchLayer
    {
        /// <summary>The layer is not known. The touch can hit all notes.</summary>
        Any,

        /// <summary>The judgment line: tap, long, and vertical notes.</summary>
        Line,

        /// <summary>The three circles above the line: top notes.</summary>
        Circles
    }
}

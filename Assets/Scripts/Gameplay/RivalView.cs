namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>How the notes, the line, and the circles of the rival look. The duel is the same for each value.</summary>
    public enum RivalView
    {
        /// <summary>Full color.</summary>
        Show = 0,

        /// <summary>Weak color, without flashes, so that the player's notes are easier to see.</summary>
        Dim = 1,

        /// <summary>Not on the screen.</summary>
        Hide = 2
    }
}

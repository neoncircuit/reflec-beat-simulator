using System;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Thrown when a song file cannot be read or installed. The message is for the player.</summary>
    public sealed class SongPackException : Exception
    {
        /// <summary>Makes the exception with a message for the player.</summary>
        public SongPackException(string message) : base(message) { }

        /// <summary>Makes the exception with a message for the player, and the cause.</summary>
        public SongPackException(string message, Exception inner) : base(message, inner) { }
    }
}

namespace ReflecBeatSimulator.Core
{
    /// <summary>A place in a chart that a player possibly cannot play.</summary>
    public sealed class ChartProblem
    {
        /// <summary>Tick of the note that has the problem.</summary>
        public int Tick { get; }

        /// <summary>Time of the note in seconds, before the audio offset of the chart.</summary>
        public double TimeSec { get; }

        /// <summary>What is wrong, for the author of the chart.</summary>
        public string Message { get; }

        /// <summary>Creates a problem at a note.</summary>
        /// <param name="note">Note that has the problem.</param>
        /// <param name="message">What is wrong, for the author of the chart.</param>
        public ChartProblem(Note note, string message)
        {
            Tick = note.Tick;
            TimeSec = note.TimeSec;
            Message = message;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ReflecBeatSimulator.Core
{
    /// <summary>
    /// Finds places in a chart that two hands possibly cannot play, and probable typing errors. It cannot tell if a
    /// note is on the beat of the music, or if the chart is fun.
    /// </summary>
    public static class ChartCheck
    {
        /// <summary>A note nearer to the side of the playfield than this is hard to touch.</summary>
        public const double EdgeX = 0.1;

        /// <summary>
        /// The fastest movement of a hand, in playfield widths in each second. This is an estimate, not a measurement.
        /// </summary>
        public const double MaxHandSpeed = 3.0;

        /// <summary>A duel must last for this part of the song, also if the player makes no mistakes.</summary>
        public const double MinDuelLength = 0.9;

        /// <summary>Ticks of a quarter note divide into this number of steps: triplets and thirty-second notes fit.</summary>
        private const int GridStepsPerBeat = 24;

        private const double Epsilon = 1e-6;

        /// <summary>Returns all the problems of a chart, in the order of their times.</summary>
        /// <param name="chart">A chart from <see cref="ChartParser"/>, so that the notes have their times.</param>
        public static List<ChartProblem> FindProblems(Chart chart)
        {
            if (chart == null)
                throw new ArgumentNullException(nameof(chart));

            List<Note> all = chart.Notes.OrderBy(n => n.Tick).ToList();
            List<Note> player = all.Where(n => !n.IsRival).ToList();
            List<Note> rival = all.Where(n => n.IsRival).ToList();

            var problems = new List<ChartProblem>();
            CheckGrid(all, chart.Timing.Ppq, problems);
            CheckEdges(player, problems);
            CheckTouches(player, problems);
            CheckHands(player, problems);
            CheckRivalCircles(player, rival, problems);
            if (rival.Count > 0)
                CheckDuel(all, chart.Rival ?? RivalConfig.Default, problems);

            return problems.OrderBy(p => p.TimeSec).ToList();
        }

        private static void CheckGrid(List<Note> notes, int ppq, List<ChartProblem> problems)
        {
            foreach (Note note in notes)
            {
                if ((long)note.Tick * GridStepsPerBeat % ppq != 0)
                    problems.Add(new ChartProblem(note, $"Tick {note.Tick} is not on the grid of the beat. Is it a typing error?"));
            }
        }

        private static void CheckEdges(List<Note> notes, List<ChartProblem> problems)
        {
            foreach (Note note in notes)
            {
                bool isOnLine = note.Type != NoteType.Top && note.Type != NoteType.BigBang;
                if (isOnLine && (note.X < EdgeX - Epsilon || note.X > 1.0 - EdgeX + Epsilon))
                    problems.Add(new ChartProblem(note, $"x is {Number(note.X)}. This is too near the side. Keep x between 0.1 and 0.9."));
            }
        }

        /// <summary>Finds notes where one touch can hit the wrong note.</summary>
        private static void CheckTouches(List<Note> notes, List<ChartProblem> problems)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                Note first = notes[i];
                double holdEnd = first.Type == NoteType.Long ? first.EndTimeSec : first.TimeSec;
                double nearEnd = first.TimeSec + 2.0 * Constants.GoodWindow;

                for (int j = i + 1; j < notes.Count && notes[j].TimeSec < Math.Max(holdEnd, nearEnd) - Epsilon; j++)
                {
                    Note second = notes[j];
                    if (!Judge.CanOneTouchHitBoth(first, second))
                        continue;

                    if (second.TimeSec < nearEnd - Epsilon)
                    {
                        problems.Add(new ChartProblem(second, second.Tick == first.Tick
                            ? "Two notes at the same time are in the same place. One touch can hit the wrong one."
                            : $"This note is only {Milliseconds(second.TimeSec - first.TimeSec)} ms after a note in the same place. Keep 200 ms between them, or move one."));
                    }
                    else if (second.Type != NoteType.BigBang)
                    {
                        problems.Add(new ChartProblem(second, "This note is below the finger that holds a long note. Move one of them."));
                    }
                }
            }
        }

        /// <summary>
        /// Finds notes that need a third finger, or a hand that is in a different place. It tries each choice of hands,
        /// so it finds a problem only if there is no good choice. The hands do not cross.
        /// </summary>
        private static void CheckHands(List<Note> notes, List<ChartProblem> problems)
        {
            var options = new List<Hands> { Hands.Anywhere };
            foreach (IGrouping<int, Note> group in notes.GroupBy(n => n.Tick))
            {
                List<Note> now = group.OrderBy(PositionOf).ToList();
                int held = notes.Count(n => n.Type == NoteType.Long && n.Tick < group.Key && n.EndTick > group.Key);
                if (now.Count + held > 2)
                {
                    problems.Add(new ChartProblem(now[0], held > 0
                        ? $"This needs {now.Count + held} fingers: {now.Count} for the notes, and {held} for the long notes that the player holds."
                        : $"This needs {now.Count} fingers. Use two notes at most."));
                    options = new List<Hands> { Hands.Anywhere };
                    continue;
                }

                List<Hands> next = NextOptions(options, now);
                if (next.Count == 0)
                {
                    problems.Add(new ChartProblem(now[0], "No hand can get here in time. Look at the large steps and the long notes before this note."));
                    next = NextOptions(new List<Hands> { Hands.Anywhere }, now);
                }

                options = next;
            }
        }

        private static List<Hands> NextOptions(List<Hands> options, List<Note> now)
        {
            // Of two options with the hands in the same places, only the one that is free sooner is of interest.
            var next = new Dictionary<(double, double, bool), Hands>();
            foreach (Hands hands in options)
            {
                if (now.Count == 2)
                {
                    if (hands.Left.CanHit(now[0]) && hands.Right.CanHit(now[1]))
                        Keep(next, new Hands(Hand.On(now[0], hands.Left), Hand.On(now[1], hands.Right)), true);
                    continue;
                }

                if (hands.Left.CanHit(now[0]))
                    Keep(next, new Hands(Hand.On(now[0], hands.Left), hands.Right), true);
                if (hands.Right.CanHit(now[0]))
                    Keep(next, new Hands(hands.Left, Hand.On(now[0], hands.Right)), false);
            }

            return next.Values.ToList();
        }

        private static void Keep(Dictionary<(double, double, bool), Hands> options, Hands hands, bool isLeft)
        {
            // This is false if a hand can be anywhere, because its position is NaN.
            if (hands.Left.X > hands.Right.X + Epsilon)
                return;

            var key = (hands.Left.X, hands.Right.X, isLeft);
            if (!options.TryGetValue(key, out Hands other) || hands.Left.FreeSec + hands.Right.FreeSec < other.Left.FreeSec + other.Right.FreeSec)
                options[key] = hands;
        }

        private static void CheckRivalCircles(List<Note> player, List<Note> rival, List<ChartProblem> problems)
        {
            foreach (Note note in rival.Where(n => n.Type == NoteType.Top))
            {
                foreach (double approach in Constants.ApproachTimeOptions)
                {
                    bool isBusy = player.Any(p => p.Type == NoteType.Top && p.Zone == note.Zone
                        && Math.Abs(note.TimeSec - approach - p.TimeSec) <= 2.0 * Constants.GoodWindow);
                    if (!isBusy)
                        continue;

                    problems.Add(new ChartProblem(note,
                        $"This rival note starts in a circle that the player uses at that moment (note speed {Number(approach)} s). Use a different circle."));
                    break;
                }
            }
        }

        /// <summary>Plays the duel without mistakes. It must not end too soon, and the player must be able to win.</summary>
        private static void CheckDuel(List<Note> notes, RivalConfig config, List<ChartProblem> problems)
        {
            var duel = new DuelState(config);
            Note last = notes[notes.Count - 1];
            foreach (Note note in notes)
            {
                if (note.IsRival)
                    duel.OnCpuJudgment(note, CpuRival.ComputeGrade(note.Tick, config.Accuracy));
                else
                    duel.OnPlayerJudgment(note, Judgment.Just);

                duel.ActivateJustReflect();
                if (!duel.IsFinished)
                    continue;

                if (duel.PlayerHp <= 0)
                    problems.Add(new ChartProblem(note, "The rival wins here, although the player makes no mistakes. Make playerHp larger."));
                else if (note.TimeSec < MinDuelLength * last.TimeSec)
                    problems.Add(new ChartProblem(note, "A player who makes no mistakes wins here, before the song ends. Make rivalHp larger."));
                return;
            }

            if (duel.ResolveOutcome() != DuelOutcome.Win)
                problems.Add(new ChartProblem(last, $"The player cannot win. Without mistakes, the player has {duel.PlayerHp} HP at the end, and the rival has {duel.RivalHp} HP."));
        }

        private static double PositionOf(Note note)
        {
            if (note.Type == NoteType.BigBang)
                return 0.5;

            return note.Type == NoteType.Top ? (note.Zone + 0.5) / 3.0 : note.X;
        }

        private static string Number(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

        private static string Milliseconds(double seconds) => (seconds * 1000.0).ToString("0", CultureInfo.InvariantCulture);

        /// <summary>One hand: the place of its last note, and the time when it can move from there.</summary>
        private readonly struct Hand
        {
            /// <summary>Position on the playfield. NaN if the hand can be anywhere.</summary>
            public readonly double X;

            /// <summary>Time when the hand can go to a new note, in seconds.</summary>
            public readonly double FreeSec;

            public Hand(double x, double freeSec)
            {
                X = x;
                FreeSec = freeSec;
            }

            /// <summary>Returns the hand after it hit a note. A bigbang is everywhere, so the hand stays.</summary>
            public static Hand On(Note note, Hand before)
            {
                double freeSec = note.Type == NoteType.Long ? note.EndTimeSec : note.TimeSec;
                return new Hand(note.Type == NoteType.BigBang ? before.X : PositionOf(note), freeSec);
            }

            /// <summary>True if the hand can be at the note, with each hit or release in the JUST window.</summary>
            public bool CanHit(Note note)
            {
                if (note.TimeSec < FreeSec - Epsilon)
                    return false;

                if (double.IsNaN(X) || note.Type == NoteType.BigBang)
                    return true;

                double timeSec = note.TimeSec - FreeSec + 2.0 * Constants.JustWindow;
                return Math.Abs(PositionOf(note) - X) <= MaxHandSpeed * timeSec + Epsilon;
            }
        }

        private readonly struct Hands
        {
            public static readonly Hands Anywhere = new Hands(new Hand(double.NaN, double.NegativeInfinity), new Hand(double.NaN, double.NegativeInfinity));

            public readonly Hand Left;
            public readonly Hand Right;

            public Hands(Hand left, Hand right)
            {
                Left = left;
                Right = right;
            }
        }
    }
}

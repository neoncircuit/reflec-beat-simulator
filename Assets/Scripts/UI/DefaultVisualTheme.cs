using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.UI
{
    /// <summary>
    /// The "Afterimage" look: dark surfaces, and moving objects that leave a trail of light.
    /// One fixed look, not a runtime skin switcher. The scene builder puts these colors into
    /// the scenes, so build the scenes again after a change.
    /// </summary>
    public static class DefaultVisualTheme
    {
        // --- Surfaces ---
        public static readonly Color Background = Rgb(0x070A15);
        public static readonly Color MenuBackground = Rgb(0x0B0F1E);
        public static readonly Color PlayfieldBackground = Rgb(0x0B0F1E);
        public static readonly Color Surface = Rgb(0x131A33);
        public static readonly Color SurfaceSelected = Rgb(0x1B2550);
        public static readonly Color Divider = Rgb(0x26315C);
        public static readonly Color Track = Rgb(0x1B2550);
        public static readonly Color Dimmer = Rgb(0x070A15, 0.78f);
        public static readonly Color CountInDimmer = Rgb(0x070A15, 0.45f);
        public static readonly Color Beam = Rgb(0x5B7CFF, 0.22f);

        // --- Text ---
        public static readonly Color TextPrimary = Rgb(0xF2F5FF);
        public static readonly Color TextMuted = Rgb(0x9AA8D6);
        public static readonly Color TextOnAccent = Rgb(0x0B0F1E);

        // --- Accents ---
        public static readonly Color Accent = Rgb(0xFFC857);
        public static readonly Color Player = Rgb(0x3D9BFF);
        public static readonly Color Rival = Rgb(0xFF4A5E);

        // --- Playfield ---
        public static readonly Color JudgmentLine = Rgb(0xF2F5FF);
        public static readonly Color JudgmentLineGlow = Rgb(0x5B7CFF, 0.28f);
        public static readonly Color Wall = Rgb(0x5B7CFF);
        public static readonly Color TopCircle = Rgb(0x2E8F63);
        public static readonly Color RivalLineGlow = Rgb(0xFF4A5E, 0.3f);
        public static readonly Color RivalCircle = Rgb(0xFF4A5E, 0.5f);

        // --- Notes. The color shows whose note it is, and the shape shows its type. ---
        public static readonly Color NoteGold = Accent;
        public static readonly Color NoteTop = Rgb(0x4FE08C);
        public static readonly Color NoteBigBang = Rgb(0xFF9A5C);
        public static readonly Color BounceFlash = Color.white;

        // --- Grades ---
        public static readonly Color GradeJust = Accent;
        public static readonly Color GradeGreat = Rgb(0x6EF0A8);
        public static readonly Color GradeGood = Rgb(0x8FB0FF);
        public static readonly Color GradeMiss = Rival;

        public const float SceneFadeDuration = 0.32f;
        public const float PanelShowDuration = 0.42f;
        public const float ChartSelectEnterDuration = 0.38f;
        public const float ChartCardStagger = 0.06f;
        public const float HudFadeDuration = 0.32f;
        public static readonly Vector2 PanelHiddenOffset = new Vector2(0f, -80f);

        /// <summary>Returns the color that shows a judgment grade.</summary>
        public static Color ColorForGrade(Judgment grade)
        {
            switch (grade)
            {
                case Judgment.Just: return GradeJust;
                case Judgment.Great: return GradeGreat;
                case Judgment.Good: return GradeGood;
                case Judgment.Miss: return GradeMiss;
                default: return TextPrimary;
            }
        }

        /// <summary>Returns the color of the side that owns a note. The center mark and the trail use it.</summary>
        public static Color ColorForOwner(Note note)
        {
            return note != null && note.IsRival ? Rival : Player;
        }

        /// <summary>Returns the color of the body of a note.</summary>
        public static Color ColorForBody(Note note)
        {
            if (note == null)
                return Player;

            if (note.Type == NoteType.Top)
                return NoteTop;

            if (note.IsGold)
                return NoteGold;

            return note.Type == NoteType.BigBang ? NoteBigBang : ColorForOwner(note);
        }

        /// <summary>Returns the color that shows a duel outcome.</summary>
        public static Color ColorForOutcome(DuelOutcome outcome)
        {
            switch (outcome)
            {
                case DuelOutcome.Win: return Accent;
                case DuelOutcome.Lose: return Rival;
                default: return TextPrimary;
            }
        }

        private static Color Rgb(int hex, float alpha = 1f)
        {
            return new Color(((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f, alpha);
        }
    }
}

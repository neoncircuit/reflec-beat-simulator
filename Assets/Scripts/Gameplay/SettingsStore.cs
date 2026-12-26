using System.IO;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// Persists user-facing gameplay settings to Application.persistentDataPath as JSON.
    /// </summary>
    public static class SettingsStore
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        /// <summary>Serializable gameplay settings container.</summary>
        [System.Serializable]
        public class GameSettings
        {
            [SerializeField] private double approachTimeSec = Constants.DefaultApproachTime;
            // From before the Dim choice. It stays, so that an old file keeps its choice.
            [SerializeField] private bool hideRivalVisuals = false;
            [SerializeField] private int rivalView = (int)RivalView.Show;
            [SerializeField] private bool straightNotes = false;
            [SerializeField] private bool autoplay = false;
            [SerializeField] private bool syncCheck = false;

            public double ApproachTimeSec
            {
                get => approachTimeSec;
                set => approachTimeSec = value;
            }

            /// <summary>How the rival looks during a song.</summary>
            public RivalView RivalView
            {
                get
                {
                    if (hideRivalVisuals)
                        return RivalView.Hide;

                    return rivalView == (int)RivalView.Dim ? RivalView.Dim : RivalView.Show;
                }
                set
                {
                    hideRivalVisuals = value == RivalView.Hide;
                    rivalView = (int)value;
                }
            }

            /// <summary>True if notes go straight to the target, without angles and bounces.</summary>
            public bool StraightNotes
            {
                get => straightNotes;
                set => straightNotes = value;
            }

            public bool Autoplay
            {
                get => autoplay;
                set => autoplay = value;
            }

            public bool SyncCheck
            {
                get => syncCheck;
                set => syncCheck = value;
            }
        }

        /// <summary>Loads stored settings, or sensible defaults if none exist.</summary>
        public static GameSettings Load()
        {
            return SafeFile.LoadJson<GameSettings>(FilePath) ?? Default();
        }

        /// <summary>Saves the given settings to disk.</summary>
        public static void Save(GameSettings settings)
        {
            if (settings == null)
                return;

            SafeFile.SaveJson(FilePath, settings);
        }

        /// <summary>Returns a fresh default settings instance.</summary>
        public static GameSettings Default()
        {
            return new GameSettings();
        }
    }
}

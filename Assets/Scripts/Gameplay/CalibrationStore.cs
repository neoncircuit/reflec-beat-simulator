using System.IO;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>
    /// Persists the calibrated input offset to Application.persistentDataPath as JSON.
    /// </summary>
    public static class CalibrationStore
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "calibration.json");

        [System.Serializable]
        private class CalibrationData
        {
            public double inputOffsetSec;
        }

        /// <summary>Saves the measured input offset.</summary>
        public static void Save(double inputOffsetSec)
        {
            var data = new CalibrationData { inputOffsetSec = inputOffsetSec };
            SafeFile.SaveJson(FilePath, data);
        }

        /// <summary>Loads the stored input offset, or 0 if there is no calibration that the game can read.</summary>
        public static double Load()
        {
            return SafeFile.LoadJson<CalibrationData>(FilePath)?.inputOffsetSec ?? 0.0;
        }
    }
}

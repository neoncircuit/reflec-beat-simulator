using System;
using System.IO;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Reads and writes small files so that a damaged file or a full disk does not stop the game.</summary>
    public static class SafeFile
    {
        /// <summary>Added to the name of a file that the game cannot read.</summary>
        public const string DamagedSuffix = ".damaged";

        /// <summary>Loads JSON. Returns null if there is no file or if the file is damaged.</summary>
        /// <param name="path">Full path of the file. A damaged file is renamed, so that the next save does not erase it.</param>
        public static T LoadJson<T>(string path) where T : class
        {
            try
            {
                return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;
            }
            catch (ArgumentException ex)
            {
                Debug.LogWarning($"SafeFile: '{path}' is damaged, so the game uses the defaults: {ex.Message}");
                KeepDamaged(path);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Debug.LogWarning($"SafeFile: cannot read '{path}': {ex.Message}");
            }

            return null;
        }

        /// <summary>Saves an object as JSON. Returns false if the file cannot be written.</summary>
        public static bool SaveJson(string path, object data)
        {
            try
            {
                Replace(path, temp => File.WriteAllText(temp, JsonUtility.ToJson(data)));
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Debug.LogWarning($"SafeFile: cannot save '{path}': {ex.Message}");
                return false;
            }
        }

        /// <summary>Writes a full temporary file first, so that a stop in the middle cannot leave a partial file.</summary>
        /// <param name="path">Full path of the file to make or replace.</param>
        /// <param name="write">Writes the content to the path that it gets.</param>
        public static void Replace(string path, Action<string> write)
        {
            string temp = path + ".tmp";
            write(temp);
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }

        /// <summary>True for a problem with the disk or with access, not with the code.</summary>
        public static bool IsFileError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException;
        }

        private static void KeepDamaged(string path)
        {
            try
            {
                File.Copy(path, path + DamagedSuffix, overwrite: true);
                File.Delete(path);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Debug.LogWarning($"SafeFile: cannot rename '{path}': {ex.Message}");
            }
        }
    }
}

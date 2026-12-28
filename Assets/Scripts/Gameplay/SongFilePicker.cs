using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Lets the player select a song file. On Android, SongFilePicker.java opens the file picker of the system.</summary>
    public static class SongFilePicker
    {
        /// <summary>A file that the player selected.</summary>
        public sealed class PickedFile
        {
            /// <summary>Full path that the game can read.</summary>
            public string Path { get; }

            /// <summary>Name of the file, for the player.</summary>
            public string Name { get; }

            private readonly bool _isCopy;

            /// <summary>Makes a result.</summary>
            /// <param name="path">Full path that the game can read.</param>
            /// <param name="name">Name of the file, for the player.</param>
            /// <param name="isCopy">True if the game made this file, and must delete it.</param>
            public PickedFile(string path, string name, bool isCopy)
            {
                Path = path;
                Name = name;
                _isCopy = isCopy;
            }

            /// <summary>Deletes the copy that the game made. It never deletes the file of the player.</summary>
            public void DeleteCopy()
            {
                if (_isCopy)
                    TryDelete(Path);
            }
        }

        /// <summary>Opens the file picker. Returns null if the player selects no file.</summary>
        /// <exception cref="SongPackException">The file cannot be read, or there is no app to select a file.</exception>
        public static async Task<PickedFile> PickAsync()
        {
#if UNITY_EDITOR
            await Task.Yield();
            string path = UnityEditor.EditorUtility.OpenFilePanel("Add songs", "", "zip");
            return string.IsNullOrEmpty(path) ? null : new PickedFile(path, Path.GetFileName(path), isCopy: false);
#elif UNITY_ANDROID
            string copy = Path.Combine(Application.temporaryCachePath, "songs-to-add.zip");
            using var picker = new AndroidJavaClass("com.neoncircuit.reflecbeat.SongFilePicker");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                picker.CallStatic("pick", activity, copy, SongPack.MaxTotalBytes + 1);

            string result;
            while (string.IsNullOrEmpty(result = picker.CallStatic<string>("getResult")))
                await Task.Yield();

            if (result == "done")
                return new PickedFile(copy, picker.CallStatic<string>("getFileName"), isCopy: true);

            TryDelete(copy);
            if (result == "cancel")
                return null;

            throw new SongPackException(result == "no-app"
                ? "This device has no app to select a file."
                : "The file cannot be read. Copy it to this device and try again.");
#else
            await Task.Yield();
            throw new SongPackException("The game cannot open files on this device.");
#endif
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (System.Exception ex) when (SafeFile.IsFileError(ex))
            {
                Debug.LogWarning($"SongFilePicker: cannot delete '{path}': {ex.Message}");
            }
        }
    }
}

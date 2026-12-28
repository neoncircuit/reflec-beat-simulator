using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using ReflecBeatSimulator.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Copies the bundled songs from StreamingAssets into persistent data, and removes songs that are not bundled now.</summary>
    public sealed class ContentBootstrapper : MonoBehaviour
    {
        private const string VersionKey = "ReflecBeatBootstrapVersion";
        private const int CurrentVersion = 1;

        /// <summary>Raised once when the bootstrap coroutine finishes (or immediately if no bootstrap is needed).</summary>
        public static event System.Action OnBootstrapComplete;

        /// <summary>Raised once if the bootstrap coroutine fails to copy one or more files.</summary>
        public static event System.Action OnBootstrapFailed;

        /// <summary>True once bootstrap has finished successfully or was skipped because the marker was up to date.</summary>
        public static bool IsComplete { get; private set; }

        /// <summary>True if the last bootstrap could not copy one or more files.</summary>
        public static bool HasFailed { get; private set; }

        /// <summary>
        /// Relative paths inside StreamingAssets/charts/ of every bundled chart file. The music comes before its
        /// chart. If an update stops between the two, the old chart is still there, and the next start does it again.
        /// Music that charts share has its own folder, because the folder of a chart that the player edited can have
        /// older music. If shared music changes, give the file a new name.
        /// </summary>
        public static IReadOnlyList<string> BundledFiles { get; } = new[]
        {
            "tutorial/tutorial.wav",
            "tutorial/tutorial.rbchart.json",
            "lantern-waltz-music/lantern-waltz.wav",
            "lantern-waltz/lantern-waltz.rbchart.json",
            "lantern-waltz-easy/lantern-waltz-easy.rbchart.json",
            "lantern-waltz-hard/lantern-waltz-hard.rbchart.json",
            "signal-drift-music/signal-drift.wav",
            "signal-drift/signal-drift.rbchart.json",
            "signal-drift-easy/signal-drift-easy.rbchart.json",
            "signal-drift-hard/signal-drift-hard.rbchart.json",
            "night-relay-music/night-relay.wav",
            "night-relay/night-relay.rbchart.json",
            "night-relay-easy/night-relay-easy.rbchart.json",
            "night-relay-hard/night-relay-hard.rbchart.json",
            "morning-kites-music/morning-kites.wav",
            "morning-kites/morning-kites.rbchart.json",
            "morning-kites-easy/morning-kites-easy.rbchart.json",
            "morning-kites-hard/morning-kites-hard.rbchart.json"
        };

        /// <summary>True if a folder in the charts folder is for a bundled song or its music.</summary>
        public static bool IsBundledFolder(string folder)
        {
            foreach (string file in BundledFiles)
            {
                if (string.Equals(file.Split('/')[0], folder, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>SHA-256 of each earlier version of a bundled chart. Add the old value here when a bundled chart changes.</summary>
        private static readonly HashSet<string> OldChartHashes = new HashSet<string>
        {
            "a828e42449609af4e179cb2eaa2204c6a79cb76cd4bcf30377d701a6437900cc", // DevSkim: ignore DS173237 - not a secret: lantern-waltz, before the shared music
            "258637d011a412e73c990e5bfe37cceb0a09d737293dcbe9765d4834780a3f99", // DevSkim: ignore DS173237 - not a secret: signal-drift, before the shared music
            "04fa42492339040260bcd67d962386ef8bb84df7c0fdf144b0c5c3d9a66c0333", // DevSkim: ignore DS173237 - not a secret: signal-drift-easy, before the shared music
            "6591dd86d06c13b5e57c903e66ba617dc12d68839c4bba796922cdff93a5c77c", // DevSkim: ignore DS173237 - not a secret: signal-drift-hard, before the shared music
            "6f820ebd6e382af7a558778dcc55ee1ab50b020ffe5df37f899c7185b67b77bf", // DevSkim: ignore DS173237 - not a secret: signal-drift, before the phrases that repeat
            "d606e633ff8fef5fee6155609c7f10c02117b595b5d7d1200e799909d3880898", // DevSkim: ignore DS173237 - not a secret: signal-drift, before more gold notes
            "8bf004bc068383155790cea7c72aee190d53c7cc015837d6640a97ee82ab34a7", // DevSkim: ignore DS173237 - not a secret: signal-drift, before the rival top notes
            "58642976dce81c8e577cb666a526915dad4e9aad68feeb60772008ab8a142dbe" // DevSkim: ignore DS173237 - not a secret: tutorial, before the gold notes
        };

        /// <summary>The music files that these charts had in their own folders before the charts shared one file.</summary>
        private static readonly string[] OldMusicFiles =
        {
            "lantern-waltz/lantern-waltz.wav",
            "signal-drift/signal-drift.wav",
            "signal-drift-easy/signal-drift-easy.wav",
            "signal-drift-hard/signal-drift-hard.wav"
        };

        /// <summary>SHA-256 of each version of the old music files.</summary>
        private static readonly HashSet<string> OldMusicHashes = new HashSet<string>
        {
            "d0b2956c6106f45b08f3339f4ba6aa4dc18d4abfa9bcb0f8c606ee17a35f36d1", // DevSkim: ignore DS173237 - not a secret: lantern-waltz music
            "142038485fb396188c955ef3fe77d5675bbeda8aa8833b1afd56b669a678ae2b", // DevSkim: ignore DS173237 - not a secret: signal-drift music
            "bfebb075bf908e0ddf000d1c375ff6bf014f5453befdad1b30d0b02b0aac3e9a" // DevSkim: ignore DS173237 - not a secret: signal-drift music, before the phrases that repeat
        };

        /// <summary>
        /// Deletes the old music files that no chart uses now. A file stays if a chart in its folder uses it, if a chart
        /// in its folder cannot be read, or if the player changed the file.
        /// </summary>
        /// <param name="destRoot">The folder of the installed charts.</param>
        public static void RemoveUnusedMusic(string destRoot)
        {
            foreach (string relativePath in OldMusicFiles)
            {
                string path = Path.Combine(destRoot, relativePath);
                try
                {
                    if (!File.Exists(path) || !ChartsUseOtherMusic(path) || !OldMusicHashes.Contains(Sha256(File.ReadAllBytes(path))))
                        continue;

                    File.Delete(path);
                    Debug.Log($"ContentBootstrapper: removed the unused music '{path}'.");
                }
                catch (Exception ex) when (SafeFile.IsFileError(ex))
                {
                    Debug.LogWarning($"ContentBootstrapper: cannot remove the unused music '{path}': {ex.Message}");
                }
            }
        }

        /// <summary>True if there are charts in the folder of the music file, and each one uses a different file.</summary>
        private static bool ChartsUseOtherMusic(string musicPath)
        {
            string folder = Path.GetDirectoryName(musicPath);
            string[] charts = Directory.GetFiles(folder, "*.rbchart.json");
            foreach (string chart in charts)
            {
                try
                {
                    string audioFile = ChartParser.Parse(File.ReadAllText(chart)).Meta.AudioFile;
                    if (Path.GetFullPath(Path.Combine(folder, audioFile)) == Path.GetFullPath(musicPath))
                        return false;
                }
                catch (RbChartException)
                {
                    return false;
                }
            }

            return charts.Length > 0;
        }

        /// <summary>The folder of the "M2 Demo" song, which was bundled before.</summary>
        private const string RetiredFolder = "demo";

        /// <summary>SHA-256 of each file of the retired song.</summary>
        private static readonly Dictionary<string, string> RetiredFileHashes = new Dictionary<string, string>
        {
            ["demo.rbchart.json"] = "d3525fe484254923187f3f2c5303460b95a772696c997adf27cef42697279e08", // DevSkim: ignore DS173237 - not a secret: M2 Demo
            ["PlaceholderBeat.wav"] = "240bdc125a3929d145ddcc4636368e6350efcf39d931c53877e165c725b9c8ee" // DevSkim: ignore DS173237 - not a secret: M2 Demo
        };

        /// <summary>
        /// Deletes the retired song from the installed charts. If the player changed or added a file in its folder, the
        /// folder stays as it is.
        /// </summary>
        /// <param name="destRoot">The folder of the installed charts.</param>
        public static void RemoveRetiredSong(string destRoot)
        {
            string folder = Path.Combine(destRoot, RetiredFolder);
            try
            {
                if (!Directory.Exists(folder) || Directory.GetDirectories(folder).Length > 0)
                    return;

                string[] files = Directory.GetFiles(folder);
                foreach (string file in files)
                {
                    if (!RetiredFileHashes.TryGetValue(Path.GetFileName(file), out string hash) || Sha256(ReadForHash(file)) != hash)
                        return;
                }

                foreach (string file in files)
                    File.Delete(file);

                // This works only on an empty folder, so it cannot delete a file that is new.
                Directory.Delete(folder);
                Debug.Log($"ContentBootstrapper: removed the retired song in '{folder}'.");
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                Debug.LogWarning($"ContentBootstrapper: cannot remove the retired song in '{folder}': {ex.Message}");
            }
        }

        /// <summary>Reads a file. Git on Windows can change the line ends of a chart, so they are always the same here.</summary>
        private static byte[] ReadForHash(string path)
        {
            return path.EndsWith(".json") ? ChartBytes(File.ReadAllText(path)) : File.ReadAllBytes(path);
        }

        private static byte[] ChartBytes(string chartJson)
        {
            return Encoding.UTF8.GetBytes(chartJson.Replace("\r\n", "\n"));
        }

        private static string Sha256(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
        }

        /// <summary>True if the text is an earlier version of a bundled chart that nobody edited.</summary>
        /// <param name="chartJson">The full text of an installed chart file.</param>
        public static bool IsOldBundledChart(string chartJson)
        {
            return OldChartHashes.Contains(Sha256(ChartBytes(chartJson)));
        }

        /// <summary>
        /// Lists the bundled files to copy: each missing file, and the music and the chart of each old chart that
        /// nobody edited. A new chart does not agree with the music of the old one.
        /// </summary>
        /// <param name="destRoot">The folder of the installed charts.</param>
        public static List<string> FilesToCopy(string destRoot)
        {
            var oldFolders = new HashSet<string>();
            foreach (string relativePath in BundledFiles)
            {
                string destPath = Path.Combine(destRoot, relativePath);
                if (relativePath.EndsWith(".json") && File.Exists(destPath) && IsOldBundledChart(ReadTextOrEmpty(destPath)))
                    oldFolders.Add(Path.GetDirectoryName(relativePath));
            }

            var files = new List<string>();
            foreach (string relativePath in BundledFiles)
            {
                if (oldFolders.Contains(Path.GetDirectoryName(relativePath)) || !File.Exists(Path.Combine(destRoot, relativePath)))
                    files.Add(relativePath);
            }

            return files;
        }

        private static string ReadTextOrEmpty(string path)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                Debug.LogWarning($"ContentBootstrapper: cannot read '{path}': {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>Writes a chart file. Returns false if the disk is full or the file cannot be written.</summary>
        private static bool TryInstall(string destPath, Action<string> write)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                SafeFile.Replace(destPath, write);
                return true;
            }
            catch (Exception ex) when (SafeFile.IsFileError(ex))
            {
                Debug.LogError($"ContentBootstrapper: cannot write '{destPath}': {ex.Message}");
                return false;
            }
        }

        private void Awake()
        {
            // These are static, so they still have the result of the last visit to this scene.
            IsComplete = false;
            HasFailed = false;
            Debug.Log($"ContentBootstrapper: charts root = {ChartRepository.ChartsRoot}");
            RemoveRetiredSong(ChartRepository.ChartsRoot);
            if (NeedsBootstrap())
            {
                Debug.Log("ContentBootstrapper: starting bundled chart copy from StreamingAssets.");
                StartCoroutine(BootstrapCoroutine());
            }
            else
            {
                Debug.Log("ContentBootstrapper: bundled charts already present; skipping copy.");
                RemoveUnusedMusic(ChartRepository.ChartsRoot);
                IsComplete = true;
                OnBootstrapComplete?.Invoke();
            }
        }

        private static bool NeedsBootstrap()
        {
            if (PlayerPrefs.GetInt(VersionKey, 0) < CurrentVersion)
                return true;

            // Re-run if a bundled file is missing (e.g. user cleared persistent data) or old.
            return FilesToCopy(ChartRepository.ChartsRoot).Count > 0;
        }

        private IEnumerator BootstrapCoroutine()
        {
            string sourceRoot = Application.streamingAssetsPath;
            string destRoot = ChartRepository.ChartsRoot;
            bool success = true;
            bool replaceExisting = PlayerPrefs.GetInt(VersionKey, 0) < CurrentVersion;

            // An update must not overwrite edits to existing charts.
            IReadOnlyList<string> files = replaceExisting ? BundledFiles : FilesToCopy(destRoot);
            foreach (string relativePath in files)
            {
                string sourceUri = sourceRoot + "/charts/" + relativePath;
                string destPath = Path.Combine(destRoot, relativePath);

                bool copied;

                if (Application.platform == RuntimePlatform.Android)
                {
                    var operation = new AndroidCopyOperation(sourceUri, destPath);
                    while (operation.MoveNext())
                        yield return operation.Current;

                    copied = operation.Success;
                }
                else
                {
                    copied = CopyFromStreamingAssetsLocal(sourceUri, destPath);
                }

                // Without its new music, a new chart would play with the old music. The next start tries again.
                if (!copied)
                {
                    success = false;
                    break;
                }
            }

            if (!success)
            {
                Debug.LogError($"ContentBootstrapper: One or more bundled files failed to copy to {destRoot}.");
                HasFailed = true;
                OnBootstrapFailed?.Invoke();
                yield break;
            }

            RemoveUnusedMusic(destRoot);
            PlayerPrefs.SetInt(VersionKey, CurrentVersion);
            PlayerPrefs.Save();

            Debug.Log($"ContentBootstrapper: bundled charts copied to {destRoot}.");
            IsComplete = true;
            OnBootstrapComplete?.Invoke();
        }

        private class AndroidCopyOperation : IEnumerator
        {
            private readonly string _sourceUri;
            private readonly string _destPath;
            private IEnumerator _inner;

            public bool Success { get; private set; } = true;
            public object Current => _inner?.Current;

            public AndroidCopyOperation(string sourceUri, string destPath)
            {
                _sourceUri = sourceUri;
                _destPath = destPath;
                _inner = Run().GetEnumerator();
            }

            public bool MoveNext()
            {
                return _inner.MoveNext();
            }

            public void Reset()
            {
                _inner.Reset();
            }

            private IEnumerable Run()
            {
                using var request = UnityWebRequest.Get(_sourceUri);
                yield return request.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
                bool failed = request.result != UnityWebRequest.Result.Success;
#else
                bool failed = request.isNetworkError || request.isHttpError;
#endif
                if (failed)
                {
                    Debug.LogError($"Bootstrap failed for {_sourceUri}: {request.error}");
                    Success = false;
                    yield break;
                }

                byte[] data = request.downloadHandler.data;
                Success = TryInstall(_destPath, temp => File.WriteAllBytes(temp, data));
            }
        }

        private static bool CopyFromStreamingAssetsLocal(string sourcePath, string destPath)
        {
            if (File.Exists(sourcePath))
            {
                return TryInstall(destPath, temp => File.Copy(sourcePath, temp, overwrite: true));
            }

            Debug.LogWarning($"Bootstrap: missing bundled file {sourcePath}");
            return false;
        }
    }
}

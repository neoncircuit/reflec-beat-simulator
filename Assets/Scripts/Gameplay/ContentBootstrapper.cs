using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ReflecBeatSimulator.Gameplay
{
    /// <summary>Copies bundled demo charts from StreamingAssets into persistent data on first launch.</summary>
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

        /// <summary>Relative paths inside StreamingAssets/charts/ of every bundled chart file.</summary>
        public static IReadOnlyList<string> BundledFiles { get; } = new[]
        {
            "demo/demo.rbchart.json",
            "demo/PlaceholderBeat.wav",
            "signal-drift/signal-drift.rbchart.json",
            "signal-drift/signal-drift.wav",
            "tutorial/tutorial.rbchart.json",
            "tutorial/tutorial.wav"
        };

        /// <summary>SHA-256 of each earlier version of a bundled chart. Add the old value here when a bundled chart changes.</summary>
        private static readonly HashSet<string> OldChartHashes = new HashSet<string>
        {
            "d606e633ff8fef5fee6155609c7f10c02117b595b5d7d1200e799909d3880898", // DevSkim: ignore DS173237 - not a secret: signal-drift, before more gold notes
            "8bf004bc068383155790cea7c72aee190d53c7cc015837d6640a97ee82ab34a7", // DevSkim: ignore DS173237 - not a secret: signal-drift, before the rival top notes
            "58642976dce81c8e577cb666a526915dad4e9aad68feeb60772008ab8a142dbe" // DevSkim: ignore DS173237 - not a secret: tutorial, before the gold notes
        };

        /// <summary>True if the text is an earlier version of a bundled chart that nobody edited.</summary>
        /// <param name="chartJson">The full text of an installed chart file.</param>
        public static bool IsOldBundledChart(string chartJson)
        {
            // Git on Windows can change the line ends.
            byte[] bytes = Encoding.UTF8.GetBytes(chartJson.Replace("\r\n", "\n"));
            using (SHA256 sha = SHA256.Create())
                return OldChartHashes.Contains(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant());
        }

        /// <summary>True if a bundled file must be copied: it is missing, or it is an old chart that nobody edited.</summary>
        private static bool NeedsCopy(string destPath)
        {
            return !File.Exists(destPath)
                || (destPath.EndsWith(".json") && IsOldBundledChart(File.ReadAllText(destPath)));
        }

        private void Awake()
        {
            Debug.Log($"ContentBootstrapper: charts root = {ChartRepository.ChartsRoot}");
            if (NeedsBootstrap())
            {
                Debug.Log("ContentBootstrapper: starting bundled chart copy from StreamingAssets.");
                StartCoroutine(BootstrapCoroutine());
            }
            else
            {
                Debug.Log("ContentBootstrapper: bundled charts already present; skipping copy.");
                IsComplete = true;
                OnBootstrapComplete?.Invoke();
            }
        }

        private static bool NeedsBootstrap()
        {
            if (PlayerPrefs.GetInt(VersionKey, 0) < CurrentVersion)
                return true;

            // Re-run if a bundled file is missing (e.g. user cleared persistent data) or old.
            string destRoot = ChartRepository.ChartsRoot;
            foreach (string relativePath in BundledFiles)
            {
                string destPath = Path.Combine(destRoot, relativePath);
                if (NeedsCopy(destPath))
                    return true;
            }

            return false;
        }

        private IEnumerator BootstrapCoroutine()
        {
            string sourceRoot = Application.streamingAssetsPath;
            string destRoot = ChartRepository.ChartsRoot;
            bool success = true;
            bool replaceExisting = PlayerPrefs.GetInt(VersionKey, 0) < CurrentVersion;

            foreach (string relativePath in BundledFiles)
            {
                string sourceUri = sourceRoot + "/charts/" + relativePath;
                string destPath = Path.Combine(destRoot, relativePath);

                // An update must not overwrite edits to existing charts.
                if (!replaceExisting && !NeedsCopy(destPath))
                    continue;

                Directory.CreateDirectory(Path.GetDirectoryName(destPath));

                if (Application.platform == RuntimePlatform.Android)
                {
                    var operation = new AndroidCopyOperation(sourceUri, destPath);
                    while (operation.MoveNext())
                        yield return operation.Current;

                    if (!operation.Success)
                        success = false;
                }
                else
                {
                    if (!CopyFromStreamingAssetsLocal(sourceUri, destPath))
                        success = false;
                }
            }

            if (!success)
            {
                Debug.LogError($"ContentBootstrapper: One or more bundled files failed to copy to {destRoot}.");
                OnBootstrapFailed?.Invoke();
                yield break;
            }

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

                File.WriteAllBytes(_destPath, request.downloadHandler.data);
            }
        }

        private static bool CopyFromStreamingAssetsLocal(string sourcePath, string destPath)
        {
            if (File.Exists(sourcePath))
            {
                File.Copy(sourcePath, destPath, overwrite: true);
                return true;
            }

            Debug.LogWarning($"Bootstrap: missing bundled file {sourcePath}");
            return false;
        }
    }
}

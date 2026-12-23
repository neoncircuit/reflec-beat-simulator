#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>
    /// Reproducible signed-APK build entry point (M8). Run via
    /// <b>Reflec Beat/Build Android APK</b> or headless:
    /// <c>-executeMethod ReflecBeatSimulator.EditorTools.AndroidBuild.Build</c>.
    /// Regenerates scenes, applies and asserts the locked build settings, signs
    /// with the keystore from environment variables, and fails the build if any
    /// step cannot be verified. See docs/build-and-sign.md.
    /// </summary>
    public static class AndroidBuild
    {
        /// <summary>APK output path, relative to the project root (gitignored).</summary>
        public const string ApkPath = "Build/Android/reflec-beat-simulator.apk";

        /// <summary>Emulator dev APK output path. Never ship this file.</summary>
        public const string EmulatorApkPath = "Build/Android/reflec-beat-simulator-emulator-dev.apk";

        private const string KeystorePathVar = "RB_KEYSTORE_PATH";
        private const string KeystorePassVar = "RB_KEYSTORE_PASS";
        private const string KeyaliasNameVar = "RB_KEYALIAS_NAME";
        private const string KeyaliasPassVar = "RB_KEYALIAS_PASS";

        /// <summary>Builds the signed Android APK end to end.</summary>
        [MenuItem("Reflec Beat/Build Android APK")]
        public static void Build()
        {
            M1SceneBuilder.Build();
            BuildConfig.Apply();
            BuildConfig.AssertLocked();
            ConfigureKeystore();

            BuildApk(ApkPath, BuildOptions.None);
        }

        /// <summary>
        /// Builds a debug-signed development APK (x86_64 and ARM64) for the Android
        /// emulator. Needs no signing env vars. The locked release settings are
        /// restored and asserted afterwards, also when the build fails.
        /// Headless: <c>scripts/build-android.sh --emulator</c>.
        /// </summary>
        [MenuItem("Reflec Beat/Build Emulator Dev APK")]
        public static void BuildEmulator()
        {
            M1SceneBuilder.Build();
            BuildConfig.Apply();
            BuildConfig.AssertLocked();

            try
            {
                using (new EmulatorBuildSettings())
                    BuildApk(EmulatorApkPath, BuildOptions.Development);
            }
            finally
            {
                BuildConfig.Apply();
                BuildConfig.AssertLocked();
            }
        }

        /// <summary>Builds the enabled scenes to an APK and fails if it cannot be verified.</summary>
        /// <param name="apkPath">Output path, relative to the project root.</param>
        /// <param name="options">Unity build options.</param>
        private static void BuildApk(string apkPath, BuildOptions options)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("AndroidBuild: no enabled scenes in Build Settings.");

            string directory = Path.GetDirectoryName(apkPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // A stale APK must not pass the exists check below.
            File.Delete(apkPath);

            BuildReport report = BuildPipeline.BuildPlayer(scenes, apkPath, BuildTarget.Android, options);

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"AndroidBuild: build failed with result {report.summary.result}.");

            if (!File.Exists(apkPath))
                throw new BuildFailedException($"AndroidBuild: expected APK missing at {apkPath}.");

            Debug.Log($"AndroidBuild: APK written to {apkPath} " +
                      $"({new FileInfo(apkPath).Length / (1024 * 1024)} MB).");
        }

        private static void ConfigureKeystore()
        {
            string path = Environment.GetEnvironmentVariable(KeystorePathVar);
            string storePass = Environment.GetEnvironmentVariable(KeystorePassVar);
            string alias = Environment.GetEnvironmentVariable(KeyaliasNameVar);
            string aliasPass = Environment.GetEnvironmentVariable(KeyaliasPassVar);

            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(storePass) ||
                string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(aliasPass))
            {
                throw new BuildFailedException(
                    "AndroidBuild: signing env vars missing. Set RB_KEYSTORE_PATH, RB_KEYSTORE_PASS, " +
                    "RB_KEYALIAS_NAME, and RB_KEYALIAS_PASS. See docs/build-and-sign.md.");
            }

            path = ConvertWslPath(path);
            if (!File.Exists(path))
                throw new BuildFailedException($"AndroidBuild: keystore not found at {path}.");

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = path;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;
        }

        // The build runs inside Windows Unity, but the wrapper scripts pass paths
        // from WSL2 (/mnt/d/...). Convert so File.Exists and Unity's signer agree.
        private static string ConvertWslPath(string path)
        {
            if (path.Length > 7 && path.StartsWith("/mnt/") && path[6] == '/')
            {
                char drive = char.ToUpperInvariant(path[5]);
                return $"{drive}:/{path.Substring(7)}";
            }

            return path;
        }
    }
}
#endif

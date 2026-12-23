#if UNITY_EDITOR
using System;
using UnityEditor;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>
    /// Temporary player settings for the emulator dev APK: x86_64 in addition to
    /// ARM64, and the Unity debug key. <see cref="Dispose"/> puts back the values
    /// that were set before. Use it in a <c>using</c> block, so that a failed build
    /// cannot leave the locked release settings changed.
    /// </summary>
    public sealed class EmulatorBuildSettings : IDisposable
    {
        /// <summary>Architectures of the emulator dev APK.</summary>
        public const AndroidArchitecture Architectures =
            AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;

        private readonly AndroidArchitecture _previousArchitectures;
        private readonly bool _previousUseCustomKeystore;
        private bool _disposed;

        /// <summary>Records the current settings and applies the emulator settings.</summary>
        public EmulatorBuildSettings()
        {
            _previousArchitectures = PlayerSettings.Android.targetArchitectures;
            _previousUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;

            PlayerSettings.Android.targetArchitectures = Architectures;
            PlayerSettings.Android.useCustomKeystore = false;
        }

        /// <summary>Restores the settings that were active before construction.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            PlayerSettings.Android.targetArchitectures = _previousArchitectures;
            PlayerSettings.Android.useCustomKeystore = _previousUseCustomKeystore;
        }
    }
}
#endif

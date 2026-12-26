# Notes: Dev build for the Android emulator

Read in the code on 2026-12-23:

- `AndroidBuild.Build()` calls `BuildConfig.Apply()` and then
  `BuildConfig.AssertLocked()`. These set and require ARM64 only. So the dev
  build cannot be a changed setting. It needs its own entry point.
- `BuildConfig.Apply()` saves the project assets. The dev build must put the
  architecture back to ARM64 in a `finally` block.
- `AndroidBuild.Build()` requires the four `RB_KEY*` signing variables. The
  dev build can use the Unity debug key, so that it does not need them.
- An APK with a different key cannot replace an installed APK with the same
  package name. Uninstall the first one before you install the second one.
- `M1SceneBuilder.Build()` makes the scenes again in each release build. The
  dev build must do the same, so that it tests the same scenes.

Result (2026-12-23):

- `AndroidBuild.BuildEmulator()` makes the dev APK. `EmulatorBuildSettings`
  sets the temporary settings and restores them.
- `scripts/build-android.sh --emulator` runs it without the signing variables.
- Both builds now delete an old APK first, so an old file cannot pass the
  "APK exists" check.
- Not tested: a real Android build of either type. The cloud container has no
  Android build support. The 6 new EditMode tests cover the settings only.

Cloud build (2026-12-26, the owner asked for it):

- The dev APK builds in a cloud session: 54 MB, ARM64 and x86_64, Android 5.1 or
  later. `docs/build-and-sign.md` has the steps.
- Unity has the Android module only as a macOS or Windows installer. The contents of the
  macOS file also work in the Linux editor.
- Unity does not give `JAVA_TOOL_OPTIONS` to Gradle, so Gradle did not find the proxy.
  Maven Central refused requests (HTTP 429), so Gradle uses the Google mirror.
- Not tested: the APK did not run on a device or an emulator. The cloud machine
  has no `/dev/kvm`.

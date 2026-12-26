# Build & Sign — Android APK (M8)

How to produce a reproducible, signed APK of the Reflec Beat Simulator from a
clean checkout. The whole pipeline is headless: WSL2 drives the Windows Unity
editor in batch mode.

## Before you start

- Install **Android Build Support** for Unity 2022.3.62f3 in Unity Hub, with
  **OpenJDK** and **Android SDK & NDK Tools**.
- Close the Unity Editor before you use a script. Two editors cannot open the
  same project.
- The scripts run in WSL (with the Windows editor) or on Linux. On Windows without
  WSL, use the **Reflec Beat** menu in the editor. For the signed build, set the
  `RB_KEY*` variables before you start Unity Hub. If your editor is in a different
  folder, set `UNITY_EXE` to its path.

## Locked build settings

`Assets/Editor/BuildConfig.cs` owns these values. Every build calls
`BuildConfig.Apply()` and then `BuildConfig.AssertLocked()`, which fails the
build (`BuildFailedException`) if any setting has drifted:

| Setting | Value |
| --- | --- |
| Package name | `com.neoncircuit.reflecbeat` |
| Version | `0.8.0` (versionCode `8`) |
| Scripting backend | IL2CPP (required for ARM64) |
| Architectures | ARM64 only |
| Min SDK | 22 (Android 5.1) |
| Target SDK | Automatic (highest installed) |
| Orientation | LandscapeLeft only |
| DSP buffer size | Best latency (`AudioManager.asset` → `m_DSPBufferSize: 1`) |
| Sustained performance mode | On (`ProjectSettings.asset` → `AndroidEnableSustainedPerformanceMode: 1`) |

To apply them by hand inside the editor: **Reflec Beat → Apply M8 Build Settings**.

## One-time keystore setup

The signing key is **never committed** (`*.keystore` is gitignored). Keep it
outside the repo:

```sh
keytool -genkeypair -v \
  -keystore /mnt/d/reflec-beat-simulator.keystore \
  -alias reflecbeat -keyalg RSA -keysize 2048 -validity 10000 \
  -storepass '<your-store-password>' -keypass '<your-key-password>' \
  -dname "CN=neoncircuit dev, OU=dev, O=neoncircuit, C=US"
```

(Unity's bundled `keytool.exe` under
`Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/` works too.)

Back the keystore up somewhere safe — an app can only ever be updated by an APK
signed with the same key.

## Environment variables

The build reads four env vars and **fails hard** if any is missing (there is no
unsigned fallback — M8's deliverable is a signed APK):

```sh
export RB_KEYSTORE_PATH=/mnt/d/reflec-beat-simulator.keystore
export RB_KEYSTORE_PASS='<your-store-password>'
export RB_KEYALIAS_NAME=reflecbeat
export RB_KEYALIAS_PASS='<your-key-password>'
```

Or keep them in a gitignored env file **outside** the repo and source it:

```sh
source /mnt/d/reflec-beat-keystore.env
```

Do not commit these exports. `scripts/build-android.sh` forwards them to the
Windows Unity process via `WSLENV`; WSL-style paths (`/mnt/d/...`) are converted
to Windows paths inside `AndroidBuild.cs`.

## Building

```sh
./scripts/build-android.sh
```

The script runs Unity batch mode with
`-executeMethod ReflecBeatSimulator.EditorTools.AndroidBuild.Build`, which:

1. Regenerates the scenes (`M1SceneBuilder.Build()`).
2. Applies and asserts the locked settings above.
3. Configures the keystore from the env vars.
4. Builds `Build/Android/reflec-beat-simulator.apk` (gitignored).
5. Fails the build unless the APK exists and the result is `Succeeded`.

`UNITY_EXE` overrides the Unity editor path if the install moves.

### Emulator dev build

The release APK is ARM64 only. To test on the x86_64 Android emulator, build a
separate dev APK:

```sh
./scripts/build-android.sh --emulator
```

Or use **Reflec Beat → Build Emulator Dev APK** in the editor. This build:

- Makes `Build/Android/reflec-beat-simulator-emulator-dev.apk` with x86_64 and
  ARM64, as a Unity development build.
- Uses the Unity debug key. It does not need the `RB_KEY*` variables.
- Puts the locked release settings back and checks them, also when the build
  fails.

Do not release this APK. It has the same package name as the release APK, but a
different key. Uninstall one before you install the other:

```sh
adb uninstall com.neoncircuit.reflecbeat
```

This also deletes the app data on that device (charts, settings, and scores).

### Build in a cloud session

A Linux cloud session can build the dev APK. The network settings of the
environment must allow `download.unity3d.com` and `dl.google.com`.

1. Install the Android tools as root. The script accepts the Android SDK license:

   ```sh
   ./scripts/setup-android-linux.sh
   ```

2. Build in a copy of the repo. The build makes the scenes again and changes
   `Library/` to Android, so do not build in your working copy. The copy has only
   the committed files:

   ```sh
   copy="$(mktemp -d)"
   git archive HEAD | tar -x -C "$copy"
   "$copy/scripts/build-android.sh" --emulator
   ```

The APK is in `Build/Android/` in the copy. It also installs on an ARM64 phone or
tablet. Each new cloud machine makes a new debug key. Thus, uninstall the APK of an
earlier session before you install a new one. Keep the release keystore out of cloud
sessions, and build the release APK on the PC.

### Version bumps

Before each release-worthy APK, bump **both** in `BuildConfig.cs`:
`BundleVersion` (e.g. `"0.9.0"`) and `BundleVersionCode` (integer, must
strictly increase for any store/sideload update flow).

## Verifying the APK

```sh
apksigner verify --print-certs Build/Android/reflec-beat-simulator.apk
```

(`apksigner` ships with the Android SDK build-tools, e.g. under Unity's
`AndroidPlayer/SDK/build-tools/*/apksigner.bat`.) Expect one signer with the
`CN=neoncircuit dev` subject.

Check for unexpected permissions:

```sh
unzip -p Build/Android/reflec-beat-simulator.apk AndroidManifest.xml | strings | grep -i permission
```

The game needs no runtime permissions; the manifest should only carry what
Unity injects by default.

## Running the tests

```sh
./scripts/run-editmode-tests.sh
```

Produces `TestResults.xml` (gitignored), prints
`total/passed/failed/result`, and exits non-zero unless every EditMode test
passes.

### Cloud sessions (Claude Code)

In a Claude Code cloud session, the SessionStart hook
(`.claude/hooks/session-start.sh`) runs `scripts/setup-unity-linux.sh`. The
script installs the Linux editor and activates a Unity license for the
container. Then `./scripts/run-editmode-tests.sh` works as above.

The cloud environment needs these settings:

- Environment variables:
  - `UNITY_EMAIL` and `UNITY_PASSWORD`: a Unity ID without two-factor login.
    Command-line activation cannot ask for a two-factor code, so use a
    separate Unity ID for cloud sessions.
  - `UNITY_LICENSE`: the contents of a `Unity_lic.ulf` file (raw XML or
    base64). The script reads a serial from it. The file itself does not
    work in the container, because Unity binds it to the machine that made
    it.
- Allowed hosts: `download.unity3d.com`, `packages.unity.com`,
  `download.packages.unity.com`, `cdn.packages.unity.com`,
  `license.unity3d.com`, `core.cloud.unity3d.com`, `activation.unity3d.com`,
  and `api.unity.com`.

If the license setup fails, the hook says so at session start, and the
error lines are in the hook log. A new session checks out `main`, so changes
to the hook or the setup script have an effect only after they are merged.

## Device verification

See `docs/device-verification.md` for the on-device checklist (calibration,
audio-sync feel, orientation, frame rate).

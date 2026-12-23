# Task: Dev build for the Android emulator

- **Sprint:** sprint-004
- **Milestone:** M8
- **Status:** In progress. The code is done. The owner must build the APK.

## Goal

Make an APK that runs on the x86_64 Android emulator on the owner's Windows
PC. The release APK is ARM64 only, and an ARM-only Unity build is not
reliable on that emulator. The release build and its locked settings do not
change.

## Done when

- [x] There is a separate build entry point for an APK with x86_64 and ARM64
- [x] After a dev build, the project settings are the same as before, also
  when the build fails. `BuildConfig.AssertLocked()` still passes.
- [x] The dev APK has its own file name, so it cannot be used as the release
- [x] EditMode tests pass (135 of 135, 2026-12-23)
- [ ] The dev APK builds on the owner's PC and starts on the emulator

## Steps

- [x] Agent: add the entry point in `Assets/Editor/`, and a script or a
  script option for it
- [x] Agent: add EditMode tests for the settings that can be tested
- [x] Agent: describe the dev build in `docs/build-and-sign.md`
- [ ] Owner: build the dev APK on the PC with
  `./scripts/build-android.sh --emulator`. The cloud container does not have
  Android build support.

## Blockers

None.

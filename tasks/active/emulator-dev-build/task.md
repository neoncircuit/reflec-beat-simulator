# Task: Dev build for the Android emulator

- **Sprint:** sprint-004
- **Milestone:** M8
- **Status:** In progress. The APK builds. The owner must start it.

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
- [x] The dev APK builds (cloud session, 2026-12-26)
- [ ] The dev APK starts on the emulator, or on a device

## Steps

- [x] Agent: add the entry point in `Assets/Editor/`, and a script or a
  script option for it
- [x] Agent: add EditMode tests for the settings that can be tested
- [x] Agent: describe the dev build in `docs/build-and-sign.md`
- [x] Agent: add `scripts/setup-android-linux.sh`, so that a cloud session can
  build the dev APK
- [ ] Owner: install the dev APK and start it

## Blockers

None.

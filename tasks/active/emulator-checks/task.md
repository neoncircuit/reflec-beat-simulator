# Task: Checks on the Android emulator

- **Sprint:** sprint-004
- **Milestone:** M8
- **Status:** Blocked

## Goal

Show that the app works on Android: it starts, loads charts, and keeps its
data. This task does not show that taps are on the beat
(`AGENTS.md`, guardrail 6).

## Done when

- [ ] Each item in `docs/device-verification.md` section 1 (smoke checks) has
  a result in `notes.md`. Frame pacing on an emulator is for information only.
- [ ] Each item in section 5 (regression sanity) has a result in `notes.md`
- [ ] Each problem is fixed, or is an item in `todo.md`

## Steps

- [ ] Owner: make an x86_64 tablet emulator in Android Studio
- [ ] Owner: install the dev APK and do sections 1 and 5
- [ ] Owner: send the results, and the logcat output of each problem
- [ ] Agent: record the results and fix the problems

## Blockers

- Needs the APK from `emulator-dev-build`.

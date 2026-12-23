# Task: Checks on a Galaxy Tab in Samsung Remote Test Lab

- **Sprint:** sprint-004
- **Milestone:** M8
- **Status:** Not started

## Goal

Show that the signed release APK works on a real Galaxy Tab. The owner has no
device, so use a remote one. This task does not show that taps are on the
beat (`AGENTS.md`, guardrail 6).

## Done when

- [ ] The signed release APK is installed on a Galaxy Tab in the lab
- [ ] Each item in `docs/device-verification.md` sections 1 and 5 has a result
  in `notes.md`
- [ ] The single-tap, rival, and hit-feedback items in section 4 have a
  result. Remote touch is mouse input, so 4-finger chords and timing are not
  in this task.
- [ ] Each problem is fixed, or is an item in `todo.md`

## Steps

- [ ] Owner: build the signed APK on the PC with `./scripts/build-android.sh`
- [ ] Owner: sign in to Remote Test Lab with a Samsung account, and check
  which Galaxy Tab models are available
- [ ] Owner: install the APK and do the checks
- [ ] Owner: send the results, and the logcat output of each problem
- [ ] Agent: record the results and fix the problems

## Blockers

None. Do `emulator-checks` first if possible: problems are easier to find
there.

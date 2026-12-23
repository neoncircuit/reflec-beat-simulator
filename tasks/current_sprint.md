# Current sprint: sprint-004

- **Milestone:** M8 — Device verification & build hardening
- **Started:** 2026-12-23
- **Goal:** Show that the app works on Android, without a device in hand.
- **Previous sprint:** sprint-003, closed 2026-11-04
  (`sprints/sprint-003/sprint.md`)

## Tasks

Do the tasks in this order.

- [ ] Dev build for the Android emulator — `active/emulator-dev-build/`.
  The code is done. The owner must build the APK.
- [ ] Checks on the Android emulator — `active/emulator-checks/`. Needs the
  dev build.
- [ ] Checks on a Galaxy Tab in Samsung Remote Test Lab —
  `active/remote-test-lab-checks/`

The owner accepted Editor playability on 2026-12-23. This opened the M8
checks (see `docs/device-verification.md`).

## Constraints

- The owner has no test device. The checks that need a device in hand stay
  in `todo.md`. No task in this sprint can show that audio sync is correct
  (`AGENTS.md`, guardrail 6).
- The release build stays ARM64 only, with the locked settings in
  `docs/build-and-sign.md`.
- Android builds and the emulator run on the owner's PC. The cloud container
  has no Android build support.

## Blockers

- `emulator-checks` needs the dev APK from `emulator-dev-build`. The owner must
  build it on the PC.

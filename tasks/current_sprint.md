# Current sprint: sprint-004

- **Milestone:** M8 — Device verification & build hardening
- **Started:** 2026-12-23
- **Goal:** Show that the app works on Android, without a device in hand.
- **Previous sprint:** sprint-003, closed 2026-11-04
  (`sprints/sprint-003/sprint.md`)

## Tasks

Do the tasks in this order.

- [ ] Dev build for the Android emulator — `active/emulator-dev-build/`.
  The APK builds in a cloud session. The owner must start it.
- [ ] Checks on the Android emulator — `active/emulator-checks/`. Needs the
  dev build.
- [ ] Checks on a Galaxy Tab in Samsung Remote Test Lab —
  `active/remote-test-lab-checks/`

These tasks are from M9. The owner made an exception on 2026-12-23, because the
M8 tasks wait for the owner's PC:

- [ ] Tutorial and demo charts — `active/bundled-charts/`. The owner must play
  them.
- [ ] Improve the authoring guide — `active/authoring-guide/`. The text is done.
  The screenshots need the owner.
- [ ] Onboarding docs — `active/onboarding-docs/`. The text is done. A person who
  does not know the project must try it.
- [ ] "Afterimage" look — `active/afterimage-look/`. The owner selected it on
  2026-12-24. The code is done. The owner must play it.

- [ ] Pause menu — `active/pause-menu/`. The owner approved the design on
  2026-12-24. The code is done. The owner must try it.
- [ ] Guide to chart a song — `active/charting-guide/`. The text is done. The
  owner must read it.
- [ ] Check of a chart in Chart Preview — `active/chart-check/`. The code is done.
  The owner must try it.
- [ ] Custom songs — `active/custom-songs/`. The owner approved the plan on
  2026-12-28. All 3 parts are done. A test on a device is open.
- [x] Bug sweep — `active/bug-sweep/`. The owner asked for it on 2026-12-24.

The owner accepted Editor playability on 2026-12-23. This opened the M8
checks (see `docs/device-verification.md`).

## Constraints

- The owner has no test device. The checks that need a device in hand stay
  in `todo.md`. No task in this sprint can show that audio sync is correct
  (`AGENTS.md`, guardrail 6).
- The release build stays ARM64 only, with the locked settings in
  `docs/build-and-sign.md`.
- Release builds and the emulator run on the owner's PC. A cloud session can build
  the dev APK (`docs/build-and-sign.md`), but it cannot run an emulator.

## Blockers

- `emulator-checks` needs Android Studio, which is not on the owner's PC yet.

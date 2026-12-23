# Backlog

Work that is not in a sprint. Do not start this work unless the owner tells
you to. Items are in roadmap order. For finished work before sprint-001, see
`archive/`.

## M0 — Calibration spike

- [ ] Verify metronome sync in the Editor
- [ ] Build to the Galaxy Tab and measure tap deltas (same check as the M8
  device items). Blocked: no device (see M8).

## M8 — Device verification & build hardening

The checklist is `docs/device-verification.md` (sections 1 to 5). The owner
accepted Editor playability on 2026-12-23, so these checks can start. The
owner has no test device. The emulator and Remote Test Lab checks are in
sprint-004.

### Android checks without a device

- [ ] Optional: add a Firebase Test Lab Game Loop scenario. The app runs a
  chart on autoplay and writes the judgment counts to a log file. Test Lab
  runs it on a physical device and uploads the log. This is the autoplay
  check of section 3 (clock and offset), not a check of the feel. First,
  check which Samsung tablets are in the Test Lab device list.

### Checks that need a device in hand

Blocked: the owner has no device. An emulator or a remote lab cannot measure
audio and touch latency (`AGENTS.md`, guardrail 6). When a device is
available (a Galaxy Tab, or a used Galaxy Tab A), do these checks. If no
device is available, the owner can decide in `PRODUCT.md` to defer them and
continue with M9.

- [ ] Verify calibration tap deltas on the device (section 2)
- [ ] Verify audio-sync feel on the device: calibrate, then play a chart, and
  play a chart on autoplay (sections 2 and 3)
- [ ] Verify 4-finger chords and long-note release timing (section 4)

## M9 — Documentation & authoring workflow

- [x] Chart Preview **Sync Check** toggle. The authoring guide says what it
  measures (frame and clock timing), and keeps the check by ear and eye.
- [ ] Polish the in-editor `Chart Preview` workflow
- [ ] Calibration: a player who misses a click can get stuck. The metronome
  stops after 16 clicks, but the game waits for 16 taps, and **Retry** does not
  show before that. Play the metronome until there are 16 taps, or show **Retry**
  from the start.

## Maintenance

No open items.

## Later (not in the roadmap)

- iOS build support
- User-selectable theme packs (after the default identity is done)

Local two-player and online play are non-features. See `PRODUCT.md`.

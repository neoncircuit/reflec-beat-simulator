# Notes: Onboarding docs

## Corrected statements

- The README gave judgment windows of 50, 100, and 150 ms. The code
  (`Constants.cs`) and `DESIGN.md` have 33, 66, and 100 ms.
- The set-up had no clone step, and used `D:\GitHub\reflec-beat-simulator`.
- The README told each person to run **Build M1 Scenes**. The scenes are in the
  repository, and this command replaces them.
- For an empty chart list, the README told people to increase `CurrentVersion` in
  the code. This replaces all bundled charts, also edited ones. A failed copy
  starts again without it.
- `docs/index.md` said that the Android checks wait for the owner's approval.

## Evidence for the set-up

A new cloud container clones the repository, imports it with Unity 2022.3.62f3,
and passes the EditMode tests. No step by hand is necessary. This does not test
Unity Hub, Windows, or an Android build.

## For the owner

- **License:** the repository is public and has no license file. Without one, other
  people have no permission to use, change, or share the code. This is the owner's
  decision.
- **Old logs:** `build-m1-log.txt` and `editmode-log.txt` are Unity logs from
  2026-07-15 in the root folder. Nothing uses them. They can be deleted.

## Calibration fix (2026-12-23)

- The calibration "click" is a 12 s track with 24 clicks. `Metronome` scheduled
  this track again on one `AudioSource` for each beat, up to 16 times. A new
  schedule stops the sound that plays, so it probably cut most clicks short. After
  the last one, the track played to its end. Then the sound stopped, but the game
  still waited for 16 taps.
- Now the track is scheduled one time, on the DSP clock, and loops until there are
  16 taps. The time of the first click and the calculation of the offset are the
  same as before.
- The owner must listen to it. The sound was not checked, and an old stored offset
  can be different after a new calibration.

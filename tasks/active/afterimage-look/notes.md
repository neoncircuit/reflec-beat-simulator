# Notes: "Afterimage" look

## Repaired

- Song cards were 16 units high, because they had no height for the list to use.
- Half of the score and combo text was off the screen.
- `GetComponent<T>() ?? AddComponent<T>()` does not work in the Unity Editor: the
  missing component is not a real null. Do not use `??` with Unity objects.
- The duel panel showed in charts without a rival.
- The calibration beat marker was behind the background.
- **Saved offset** did not change at the end of a calibration.

## Decisions

- A tap on a song selects it, and **Play** starts it. Before, a tap started it.
- The look is in the scenes, not in the UI scripts. See "Look and layout" in
  `docs/architecture.md`.
- The value in play is named "Score", because it starts at 0% and goes up.

## Open

- Only gold notes that are not rival notes bounce. The bundled charts have two,
  both in "Signal Drift". The bounce is the best part of the look, so more gold
  notes can help. The owner must decide.
- The frame rate on a tablet is not known. Each note draws 9 more sprites.

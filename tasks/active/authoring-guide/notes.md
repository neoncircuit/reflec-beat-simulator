# Notes: Improve the authoring guide

## Corrected statements

- The `persistentDataPath` folders used the old company name, and the wrong
  Windows folder (`Local`, not `LocalLow`).
- **Just Reflect** was said to appear. It is always there, and becomes active.
- A bad `zone` or `durationTicks` was said to give a note that is not judged.
  The parser rejects the full chart.
- `accuracy` changes only the grade of the CPU, not the damage.

## Found in the code

- **Create Chart** with the name of an existing chart replaces its JSON without
  a warning. All its notes are lost. Fixed on 2026-12-23: it now refuses, and the
  window shows the reason.
- The **Autoplay** toggle has no effect. `GameController` always uses autoplay in
  a preview. Fixed on 2026-12-23. **Sync Check** is off when **Autoplay** is off,
  because it measures autoplay.

## Screenshots to take

1. The **Chart Preview** window with the bundled charts in the list.
2. The **New Chart** section with the values of the first worked example.
3. `GameplayScene` in a preview, with notes on the screen.
4. The results panel with the Sync Check line.
5. "Signal Drift" with the HP bars, the gauge, and the reflect button.

# Notes: Bug sweep

A script played the game in the Linux Editor. No person and no device did these
checks.

## Fixed

The script showed the first three bugs and the damaged save files before and
after the fix. It checked the others only after the fix.

- **Calibration made good taps a MISS.** The game corrected the time of a tap
  with the input offset, but not the time when a note becomes a MISS. With an
  offset of 80 ms, a tap that was 40 ms late was a MISS. Now it is a GREAT.
  With an offset of more than 100 ms, a correct tap was always too late. The
  same was true for the release of a long note.
- **A held note took the next tap near it.** The tap did nothing, and the other
  note became a MISS.
- **A press on Reflect also hit notes** at the right edge.
- **A damaged save file stopped the game.** Now the game uses the defaults and
  keeps the damaged file with the name `*.damaged`.
- **Calibration counted presses on its own buttons**, and taps before the first
  click.
- **A hand on the screen changed autoplay**, and thus the Sync Check result.
- **A song that did not open gave no message.** A failed install of the bundled
  songs could stay on "Loading charts..." and hide the songs that were there.
- **A preview with only rival notes ended at once.**
- **Very large numbers in a chart** became wrong times. Now the parser refuses
  the chart.

## Open

- The notes on the screen follow the raw song time. The input offset does not
  move them. Examine this on a device.
- There is no pause and no way to leave a song (`todo.md`).

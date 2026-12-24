# Notes: Tutorial and demo charts

- `scripts/generate-bundled-charts.py` makes the audio and the chart from one
  list of events, so each note is on a sound. To change a chart, change the
  script and run it. Do not edit the JSON by hand.
- The game has no tutorial text. The tutorial teaches by order: tap, long,
  vertical, top, bigbang, and then a review. Each section has three measures of
  notes and one measure of rest.
- "Signal Drift" starts at 128 BPM and goes to 144 BPM. The player and the
  rival take turns.
- HP in "Signal Drift" is 650 (player) and 540 (rival). It was 480 before the owner
  asked for more gold notes on 2026-12-24: they fill the gauge faster. With the default 100, a
  duel ends after about 28 JUST hits. A simulated player who hits every note
  plays the full song and wins with Just Reflect, or loses without it. A player
  who misses every note loses before the end.
- `ContentBootstrapper` copied all bundled files again when one was missing. An
  update with new charts would overwrite edits to the old demo chart. Now it
  copies only the missing files, and old charts that nobody edited. When you change a
  bundled chart, add the SHA-256 of the old file to `OldChartHashes`.
- A check of the audio (outside the repository) found a sound at each note. The
  difference was constant within about 4 ms, before and after the tempo change.
  This does not replace a check by ear, and it says nothing about a device.

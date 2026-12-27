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
- The first melody of "Signal Drift" was 16 pitches that started again after 16
  notes. On 2026-12-24 the owner asked for phrases that repeat. The length, the
  tempo, the HP, and the number of notes did not change. Eighth notes between the
  beats went from 32% to 20% of the player rhythm, so it can be a little easier.
- "Signal Drift (Easy)" keeps 59 of the 106 player notes, and all rival notes. HP is
  550 (player) and 300 (rival). In a simulation, GOOD on each note wins with Just
  Reflect. Its music is a copy, which adds 3.7 MB to the app.
- "Signal Drift (Hard)" adds 45 `vertical` notes to the 106 player notes, all on a
  beat. The owner asked for it on 2026-12-25. HP is 650 (player) and 740 (rival). In a
  simulation, GREAT on each note wins with Just Reflect, and GOOD does not.
- A script calculated the speed of the hands, if they do not cross: 0.75 screen
  widths in a second for the easy and the medium chart, and 1.25 for the hard chart.
- The three charts had three copies of the same music (11 MB in the app). Now they
  share one file, and the app is 7 MB smaller. Each chart keeps its folder, because
  the high scores and the edits of a player use the folder.
- The shared music has its own folder. The `signal-drift` folder can have the music
  from before 2026-12-24, if the player edited that chart.
- The song list was in the order of the folder names, so the tutorial was last. Now the
  easiest song is first.
- On 2026-12-25 the owner decided to remove "M2 Demo", a test song from M2. The tutorial
  is now the first song. An update deletes the installed copy only if each file in its
  folder is the original.
- When a bundled chart changes, its music changes too. `ContentBootstrapper` now
  copies the music and then the chart. Before, an old installation got the new
  chart with the old music.
- `ContentBootstrapper` copied all bundled files again when one was missing. An
  update with new charts would overwrite edits to the old demo chart. Now it
  copies only the missing files, and old charts that nobody edited. When you change a
  bundled chart, add the SHA-256 of the old file to `OldChartHashes`.
- A check of the audio (outside the repository) found a sound at each note. The
  difference was constant within about 4 ms, before and after the tempo change.
  This does not replace a check by ear, and it says nothing about a device.
- "Lantern Waltz" is the second song: 3/4 time, 132 BPM, D major, and no rival. It
  fills the step between the easy and the medium "Signal Drift". In the bridge, each
  measure has a circle and then two vertical notes, as the step of a waltz. The owner
  merged it on 2026-12-25, and then asked for an easy and a hard version.
- The hard waltz adds the accompaniment for the left hand, as on a piano. The levels of
  the bundled charts are 1 to 8.
- "Night Relay" is the third song: 170 BPM, E minor, and a duel. The owner selected it
  from two samples on 2026-12-26, listened to the full song, and then asked for the chart.
  `scripts/night_relay_music.py` makes the music. The other script makes the chart from
  the same melody rows, and stops if a player note has no sound.
- The level (5) is an estimate. The chart has 134 player notes, and no two of them on
  adjacent eighth notes: at 170 BPM they are 176 ms apart, and the limit is 200 ms. A
  hard version can use them only at different positions.
- The rival has 30 notes, all in the rests of the melody. They are on the arpeggio, so the
  music has no extra sounds for them. HP is 620 (player) and 690 (rival). In a simulation,
  GREAT on each note wins with Just Reflect, and GOOD does not.
- "Night Relay (Hard)" adds 68 `vertical` notes, all on a beat, to the 134 notes of the medium
  chart. The owner asked for it on 2026-12-26, with a shape that helps a player to start with
  hard charts: an easy start, a rest, and one short peak. HP is 650 (player) and 960 (rival).
  In the break, some added notes are at the same time as a rival note.
- The two charts share `night-relay-music/`. The music did not change.
- "Night Relay (Easy)" keeps 75 of the 134 player notes, and all 30 rival notes. The owner asked
  for it on 2026-12-26. There is one beat or more between two notes, but a beat is only 353 ms at
  170 BPM, so most measures have two notes. HP is 580 (player) and 390 (rival). In a simulation,
  GOOD on each note wins with Just Reflect. The level (3) is an estimate.
- "Morning Kites" is the fourth song: 138 BPM, F major, and no rival. The owner selected it from two
  samples on 2026-12-26, listened to the full song, and then asked for the chart. Its purpose is
  to teach hard charts, so the hard version came first. It has 176 notes, and its level (6) is an
  estimate.
- At 138 BPM, eighth notes are 217 ms apart, so groups of eighth notes obey the 200 ms limit.
- `scripts/song_sounds.py` has the sounds that the scripts for the music share.
- "Morning Kites" (medium) keeps 119 of the 176 notes of the hard chart. The owner asked for it on
  2026-12-27. The other hand plays only between the melody notes. Two notes together and groups of
  eighth notes are only in the last chorus. The level (4) is an estimate.
- "Morning Kites (Easy)" keeps 75 of the 119 notes of the medium chart. The owner asked for it on
  2026-12-27. There is one beat or more between two notes, and never two notes together. The
  level (2) is an estimate.

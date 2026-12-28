# Authoring charts for Reflec Beat Simulator

This guide describes how to create a `*.rbchart.json` chart from scratch and preview it inside the Unity editor. You do **not** need to write any code.

To decide which sounds of a song get a note, read [`charting-to-music.md`](./charting-to-music.md).

## Quick workflow

1. Open Unity and load the project.
2. Choose **`Reflec Beat / Chart Preview`** from the menu.
3. In the **New Chart** section, give the chart a name, browse to an audio file (`.wav`, `.mp3`, or `.ogg`), and click **Create Chart**.
4. Edit the generated JSON file with your favorite text editor.
5. Return to the **Chart Preview** window, select the chart, set a start time and duration, and click **Preview Section**. Leave **Autoplay** and **Sync Check** on.
6. The editor opens `GameplayScene`, enters Play mode, and plays the notes inside the selected range.
7. Check by ear and eye that each note is on the beat. If it is not, change `audioOffsetMs` or the note ticks and preview the same section again. If the results line says **OUTSIDE TARGET**, the run was not smooth: preview the section again before you judge the sync.
8. Play the full chart from `ChartSelectScene` with **Sync Check** on.

---

## Where charts live

At runtime the simulator reads charts from:

```text
Application.persistentDataPath/charts/<chart-folder>/
    <chart-name>.rbchart.json
    <audio-file referenced by meta.audioFile>
```

The **Chart Preview** window creates this folder layout for you. If you prefer to do it by hand, create the folder and place both files there.

### Share music between charts

If a song has more than one level, make one folder for each chart, and one folder for
the music. Then give the path of the music in each chart:

```text
charts/my-song-music/my-song.ogg
charts/my-song-easy/my-song-easy.rbchart.json
charts/my-song-hard/my-song-hard.rbchart.json
```

In both charts, `audioFile` is `"../my-song-music/my-song.ogg"`. Use `/`, not `\`. The
charts of "Signal Drift", "Lantern Waltz", "Night Relay", and "Morning Kites" do this. The music
must be in the `charts` folder. When you give the charts to another person, include the music folder.

### Give a song to other people

1. Open **`Reflec Beat / Chart Preview`**, and select one chart of the song.
2. Click **Export Song...**, and select where to save the file.

The result is one zip file. It has the music, and all the charts that use this music. The
export does the same checks as the game, and tells you if there is an error.

The other person copies the file to their device, taps **Add songs** in the song menu, and
selects the file. The game checks the file, shows the songs, and adds them only after a tap on
the yellow button. If a song is on the device already, the game says so before it replaces it.

A song that the player added has the tag **Added**. To delete it, select it and tap **Remove**.
Each level of a song is removed separately. The music goes with the last level that uses it.
If you send a new version with different notes, the high score of the old version is deleted.

Only share music and charts that you have the right to share.

### What about official Reflec Beat charts?

There is **no** Konami / Reflec Beat Plus chart or audio file you can legally ship or test with in this project. Use:

- the bundled charts under `StreamingAssets/charts/` (copied on first launch), or
- original / CC-licensed audio plus a hand-authored `*.rbchart.json` (this guide).

A typical fan track pack looks like: chart JSON + audio (+ optional cover art later). **Thumbnails** are not wired into chart select yet; when added, expect something like `cover.png` beside the JSON without changing the timing format.

### Finding `persistentDataPath`

- **Unity Editor on Windows:** `C:\Users\<you>\AppData\LocalLow\neoncircuit\Reflec Beat Simulator`
- **Unity Editor on Linux:** `~/.config/unity3d/neoncircuit/Reflec Beat Simulator`
- **Android:** `/storage/emulated/0/Android/data/com.neoncircuit.reflecbeat/files/`

If you start Unity on Windows from WSL, use the Windows path.

Use the **Refresh** button in the Chart Preview window after adding folders manually.

---

## JSON format reference

A chart is one JSON object with three required sections (`meta`, `timing`, and `notes`) plus an optional `rival` section for duel charts.

```jsonc
{
  "version": 1,
  "meta": {
    "title": "My Song",
    "artist": "My Artist",
    "charter": "My Name",
    "audioFile": "beat.wav",
    "difficulty": "EASY",
    "level": 3
  },
  "timing": {
    "ppq": 480,
    "audioOffsetMs": 0,
    "bpmChanges": [
      { "tick": 0, "bpm": 128.0 }
    ]
  },
  "rival": {
    "accuracy": 0.95,
    "rivalHp": 100,
    "playerHp": 100
  },
  "notes": [
    { "tick": 480, "type": "tap", "x": 0.25 },
    { "tick": 960, "type": "tap", "x": 0.75, "gold": true },
    { "tick": 1440, "type": "tap", "x": 0.5, "rival": true }
  ]
}
```

The top-level `rival` block is optional and only needed for duel charts.

### `meta`

| Field | Type | Meaning |
| --- | --- | --- |
| `title` | string | Song title shown in the chart list. |
| `artist` | string | Song artist. |
| `charter` | string | Person who wrote the chart. |
| `audioFile` | string | Filename of the audio file inside the chart folder. It can also be in a folder next to it: see [Share music between charts](#share-music-between-charts). |
| `difficulty` | string | Difficulty label, e.g. `EASY`, `MEDIUM`, `HARD`. |
| `level` | integer | Numeric level. |

### `timing`

| Field | Type | Meaning |
| --- | --- | --- |
| `ppq` | integer | Ticks per quarter note. The simulator expects `480`. |
| `audioOffsetMs` | number | Where tick 0 occurs in the audio, in milliseconds. Positive = tick 0 is after the audio start; negative = tick 0 is before the audio start. |
| `bpmChanges` | array | At least one `{ "tick": int, "bpm": number }`. The first entry should normally be at tick `0`. Later entries change tempo mid-song. |

### `notes`

Every note has `tick` and `type`. Other fields depend on the type.

| Type | Extra fields | Meaning |
| --- | --- | --- |
| `tap` | `x` (0.0–1.0) | Tap when it reaches the judgment line. |
| `vertical` | `x` (0.0–1.0) | Falls straight down at fixed `x`. |
| `long` | `x` (0.0–1.0), `durationTicks` (int) | Press at the head, hold, release at the tail. |
| `top` | `zone` (0, 1, or 2) | Hit in one of the three circles above the line. |
| `bigbang` | none | Full-width; any touch in the time window counts. |

`x` is where the note gets to the line. The game selects the path to it, so a chart does not contain angles or bounces. Notes move like a puck in air hockey: taps come at an angle, and some bounce off a wall. `top` notes come at a small angle. Some long notes come at a small angle, and some at a large angle. `vertical` and `bigbang` notes do not move sideways. The game also draws a line between taps on the same spot, and between quick taps that go to a spot near it.

`x` is normalized across the judgment line: `0.0` is the left edge, `0.5` is center, `1.0` is the right edge.

Every note can also carry two optional booleans:

- `rival` — `true` means the CPU rival owns the note. Rival notes travel upward and are judged automatically by the CPU.
- `gold` — `true` means the note gives a bigger gauge reward on a player hit, or extra damage when the CPU hits a rival note.

Both default to `false`. See [Duel charts](#duel-charts) below for a full example.

---

## Worked example: your first chart

This example uses the music of the bundled tutorial. Its tempo is 110 BPM, and
its first sound is at the start of the file, so the offset is `0`. You can use
the same steps for your own music.

1. Open **`Reflec Beat / Chart Preview`**.
2. In **New Chart**, type the name `first_chart`. Browse to
   `Assets/StreamingAssets/charts/tutorial/tutorial.wav`. Click **Create Chart**.
   If a chart with that name exists, the window tells you to use a different name.
   It does not change the existing chart.
3. Open the new `first_chart.rbchart.json`. Its path is in the status line of the
   window. Replace all its text with this chart, and save it:

   ```json
   {
     "version": 1,
     "meta": {
       "title": "First Chart",
       "artist": "Original",
       "charter": "Me",
       "audioFile": "tutorial.wav",
       "difficulty": "EASY",
       "level": 1
     },
     "timing": {
       "ppq": 480,
       "audioOffsetMs": 0,
       "bpmChanges": [
         { "tick": 0, "bpm": 110 }
       ]
     },
     "notes": [
       { "tick": 3840, "type": "tap", "x": 0.25 },
       { "tick": 4320, "type": "tap", "x": 0.75 },
       { "tick": 4800, "type": "long", "x": 0.5, "durationTicks": 960 },
       { "tick": 6240, "type": "vertical", "x": 0.25 },
       { "tick": 6720, "type": "top", "zone": 2 },
       { "tick": 7680, "type": "bigbang" }
     ]
   }
   ```

4. Select **First Chart** in the list. Set **Start Time** to `0` and **Duration**
   to `12`. Click **Preview Section**.
5. You hear eight clicks (two measures). Then the drums start, and the first note
   is on the first drum beat.

What each note does:

| Tick | Place in the music | Note |
| --- | --- | --- |
| 3840 | Measure 3, beat 1 | Tap on the left |
| 4320 | Measure 3, beat 2 | Tap on the right |
| 4800 | Measure 3, beat 3 | Hold in the center for 960 ticks (two beats), to measure 4, beat 1 |
| 6240 | Measure 4, beat 2 | Vertical note on the left |
| 6720 | Measure 4, beat 3 | Top note in the right zone |
| 7680 | Measure 5, beat 1 | Big bang |

Now try to change it:

- Move a note by one beat: add `480` to its `tick`.
- Move a note by half a beat: add `240`.
- Set `audioOffsetMs` to `200`, and preview again. All notes are now late. This is
  how a wrong offset looks and sounds. Set it back to `0`.

For a longer example, open the bundled tutorial chart. It has one section for
each note type.

---

## Tick math

With `ppq = 480`:

- 1 quarter note = `480` ticks
- 1 eighth note = `240` ticks
- 1 sixteenth note = `120` ticks
- 1 measure in 4/4 = `1920` ticks

The tick of a note in 4/4 is:

```text
tick = (measure - 1) * 1920 + (beat - 1) * 480
```

Add `240` for the "and" between two beats.

So a note on beat 2 of measure 5 is at tick `(4 measures * 1920) + (1 beat * 480) = 8160`.

BPM changes are expressed in ticks too. A tempo change on beat 3 of measure 8 is at tick `(7 * 1920) + (2 * 480) = 14400`.

The **Chart Preview** window uses seconds. With one tempo, and `audioOffsetMs` at
`0`, convert like this:

```text
seconds = tick / 480 * 60 / BPM
tick    = seconds * BPM / 60 * 480
```

For example, tick `3840` at 110 BPM is at `3840 / 480 * 60 / 110 = 4.36` seconds.
If the chart has an offset, add it to the seconds.

---

## Audio offset

`audioOffsetMs` is the single value that lines the chart up with the music.

### Find the tempo and the offset of your own music

1. Open the audio file in an audio editor that shows the time, for example
   Audacity.
2. Find the time of the first beat. This time in milliseconds is your first
   `audioOffsetMs`. A first beat at 0.132 seconds gives `132`.
3. Find a clear beat much later in the song, and count the beats between the two.
4. Calculate the tempo: `BPM = beats * 60 / (later time - first time)`, with the
   times in seconds. For example, 96 beats in 45 seconds is
   `96 * 60 / 45 = 128` BPM.
5. If the result is almost a whole number, try the whole number first.

A wrong BPM and a wrong offset are different problems. If all notes are late by
the same time, change the offset. If the notes start on the beat and then move
away from it, change the BPM.

### Adjust the offset

- Set it to `0` first and place a `tap` note at tick `0`.
- Preview the first few seconds. If the note appears **before** the beat, increase `audioOffsetMs` (move tick 0 later in the audio). If it appears **after** the beat, decrease it.
- Adjust in 10–50 ms steps until the first beat is visually on the judgment line at the moment you hear it.

Do not shift notes forward/backward in the `notes` array to fix sync — change `audioOffsetMs` instead.

---

## Note-type examples

### `tap`

```json
{ "tick": 480, "type": "tap", "x": 0.5 }
```

### `long`

```json
{ "tick": 960, "type": "long", "x": 0.25, "durationTicks": 960 }
```

The head is at tick `960`; the tail is at tick `960 + 960 = 1920`.

### `vertical`

```json
{ "tick": 1440, "type": "vertical", "x": 0.75 }
```

### `top`

```json
{ "tick": 1920, "type": "top", "zone": 1 }
```

`zone` 0 is left, 1 is center, 2 is right.

### `bigbang`

```json
{ "tick": 2400, "type": "bigbang" }
```

---

## Duel charts

A chart becomes a single-player duel against a CPU rival as soon as at least one note has `"rival": true`. The player plays their own notes as usual, while the CPU automatically judges the rival notes travelling in the opposite direction.

### Optional duel config

If you omit the top-level `rival` block, these defaults are used:

| Field | Default | Meaning |
| --- | --- | --- |
| `accuracy` | `0.95` | How likely the CPU is to earn a JUST on each rival note (`0.0` to `1.0`). It does not change the damage. |
| `rivalHp` | `100` | Starting HP for the CPU rival. |
| `playerHp` | `100` | Starting HP for the player. |

### Duel example

```jsonc
{
  "version": 1,
  "meta": { /* ... */ },
  "timing": { /* ... */ },
  "rival": {
    "accuracy": 0.95,
    "rivalHp": 100,
    "playerHp": 100
  },
  "notes": [
    { "tick": 480,  "type": "tap", "x": 0.25 },
    { "tick": 960,  "type": "tap", "x": 0.75, "gold": true },
    { "tick": 1440, "type": "tap", "x": 0.50, "rival": true },
    { "tick": 1920, "type": "tap", "x": 0.50, "rival": true, "gold": true }
  ]
}
```

### How the duel plays

- Player notes still move toward the judgment line and are tapped normally.
- A preview does not run the duel. Play the full chart from `ChartSelectScene` to see the rival, the HP, and the gauge.
- Rival notes move upward to the red line of the rival and are judged by the CPU. They start at the judgment line, at the place of the last player hit, and go to their `x`. Rival `top` notes go to one of the three red circles of the rival.
- Every player hit builds a **Just Reflect gauge**; gold notes build it faster.
- When the gauge is full, the **Just Reflect** button becomes active. Pressing it empties the gauge and damages the rival.
- If the player misses a note, or the CPU lands a rival hit, the player loses HP.
- The duel ends when the song finishes or one side's HP reaches zero. The result is shown on the results screen.

### Choose the HP values

These values are the same for all charts:

| Event | Result |
| --- | --- |
| The CPU hits a rival note | The player loses 8 HP (12 for a gold note) |
| The player misses a note | The player loses 5 HP |
| The player hits a note | The gauge goes up: JUST 15, GREAT 10, GOOD 5 (and 10 more for a gold note) |
| The player uses **Just Reflect** (needs a gauge of 100) | The rival loses 30 HP |

The default of 100 HP is only for short charts. The CPU never misses, so 13 rival
notes always empty a player HP of 100. About 28 JUST hits empty a rival HP of 100.

Calculate the values for a full song. This is how the bundled chart "Signal
Drift" got its values:

1. **Damage from the rival.** It has 37 rival notes, and 2 of them are gold:
   `37 * 8 + 2 * 4 = 304` HP.
2. **`playerHp`.** Add HP for mistakes. `650` leaves 346 HP after the rival
   damage. This is enough for 69 misses.
3. **Damage to the rival.** It has 106 player notes, and 13 of them are gold. With
   GREAT on each note, the gauge gets `106 * 10 + 13 * 10 = 1190` points. That is 11
   reflects, or `11 * 30 = 330` HP.
4. **`rivalHp`.** Use a value above step 3, so that the duel does not stop before the
   song. With `540`, the rival has 210 HP left. The player has 346, so the player
   wins.
5. **Check the other side.** A player who hits all notes but never uses **Just
   Reflect** has 346 HP, and the rival has 540. That player loses, so the button is
   important.

If the song ends first, the side with more HP wins.

### Authoring tips

- Start with only a few rival notes and test the HP/gauge balance before adding more.
- Keep rival note density lower than player note density; the CPU never misses, so too many rival notes can feel unfair.
- Use gold notes sparingly. On the player side they bounce off both walls and accelerate gauge gain; on the rival side they deal extra damage. "Signal Drift" puts them on the last or strongest notes of its phrases.

---

## BPM changes

```jsonc
"bpmChanges": [
  { "tick": 0, "bpm": 128.0 },
  { "tick": 7680, "bpm": 160.0 }
]
```

Every note after tick `7680` uses the new BPM. Notes before it keep the old BPM.

### Example: the tempo change in "Signal Drift"

The bundled chart "Signal Drift" goes from 128 BPM to 144 BPM at the start of
measure 23:

```jsonc
"bpmChanges": [
  { "tick": 0, "bpm": 128.0 },
  { "tick": 42240, "bpm": 144.0 }
]
```

- The tick is `(23 - 1) * 1920 = 42240`.
- The time is `42240 / 480 * 60 / 128 = 41.25` seconds.
- After the change, count the ticks in the same way. A measure is still 1920
  ticks. Only its length in seconds changes.

To check a tempo change, preview from a few seconds before it. For this chart, set
**Start Time** to `38` and **Duration** to `10`. If the notes are on the beat before
the change but not after it, the tick or the new BPM is wrong. Do not change
`audioOffsetMs` for that.

---

## Notes that a player can hit

The parser rejects values that are out of range, for example a negative `tick` or an
`x` above `1.0`. It does not check if a player can hit the notes. Follow these rules,
so that the game can match each touch to the correct note:

- Keep notes in the same place at least 200 ms apart. The time window of a note is
  100 ms before and after it. At 144 BPM, eighth notes are 208 ms apart. Sixteenth
  notes are too close, unless their positions are different.
- For two notes at the same tick, make the difference in `x` more than `0.15`. A tap
  can hit a note up to `0.075` away.
- Do not put a `bigbang` note at the same tick as another player note. One touch can
  match both. A `top` note can be at the same tick as a note on the line, because the
  game knows if a touch is on the line or on the circles.
- Use two fingers at most. A finger that holds a `long` note counts.
- Keep `x` between about `0.1` and `0.9`, so that notes are not at the edge of the
  screen.

### The check in Chart Preview

Select a chart in **`Reflec Beat / Chart Preview`**. The **Check** section shows the
number of notes, and how busy the chart is. It also lists the places that break the
rules above, and these places:

- A tick that is not on the grid of the beat. This is usually a typing error.
- A step that no hand can make in time. The limit is an estimate: 3 screen widths in
  a second.
- A duel that the player cannot win, or that ends before 90% of the song, if the
  player makes no mistakes.

Click **Go To** to set the start time to 2 seconds before the place. Then click
**Preview Section**. When you change the chart file and go back to the window, the
check runs again.

The check is a help, not a rule. You can play a chart that has a warning. The check
cannot tell if a note is on the beat, or if the chart is fun.

---

## Previewing a section

1. Open **`Reflec Beat / Chart Preview`**.
2. Select the chart in the list.
3. Set **Start Time** and **Duration** in seconds of the audio file. A good first preview is `Start = 0`, `Duration = 10`.
4. Leave **Autoplay** on. To play the section yourself, turn it off. Then **Sync Check** is off too, because it measures autoplay. A preview does not save a high score.
5. Leave **Sync Check** on.
6. Click **Preview Section**.

The editor opens `GameplayScene` and plays notes whose head time is inside `[start, start + duration)`. Autoplay hits every player note at the time that the chart gives, so you can verify sync by ear and eye: each hit must land on the beat of the music. If the hits are early or late, change `audioOffsetMs` or the note ticks. Preview the same section again before you add more notes.

### What Sync Check shows

When the section ends, the results panel shows a Sync Check line. It tells you if the run was smooth enough to judge. It does not tell you if the chart is correct.

**WITHIN TARGET** means all of these are true:

- misses = 0
- max timing delta is under 20 ms. One frame at 60 fps is 16.7 ms.
- clock drift is under 16 ms, or under one step of the audio clock if that is longer. The step is 21.3 ms on a computer with a buffer of 1024 samples at 48 kHz.

**OUTSIDE TARGET** means that the editor had slow frames, clock drift, or a missed note in that run. Close other programs and preview the section again. Do not change the chart because of this line. A run at less than 50 fps can say **OUTSIDE TARGET** with a correct chart. The time before the music starts does not count.

Sync Check cannot find a wrong `audioOffsetMs` or a wrong tick. Autoplay uses the chart's own times, so a chart that is off the beat can still say **WITHIN TARGET**. Only your ear and eye can find that error.

This check does not prove sync on a device. Device checks stay in [`device-verification.md`](./device-verification.md).

Sync Check does not drive rival notes. Autoplay skips notes with `"rival": true`. Those notes do not add misses to this line. Play a duel chart from Chart Select and watch the rival notes separately.

### Preview boundaries

- Notes whose head is before the start time are skipped.
- Notes whose head is at or after the end time are skipped.
- Place section boundaries on measure lines and avoid previewing inside a long note.

---

## Playing the full chart

When the previews sound and look on the beat, play the complete chart:

1. Stop Play mode.
2. Open `Assets/Scenes/ChartSelectScene`.
3. Press **Play**.
4. Turn **Sync Check** on.
5. Select the chart from the list.

The simulator loads the full chart and audio and plays from the beginning. Check the sync by ear and eye again. The Sync Check line on the results panel has the same meaning as in a preview.

---

## Content reminder

Only use audio, charts, and artwork you have the right to distribute. The bundled charts and their audio are original generated content (`scripts/generate-bundled-charts.py` makes the tutorial and "Signal Drift"). They have the CC BY 4.0 license: see the root [`README.md`](../README.md#license). Recreating official Reflec Beat patterns from memory or transcription is still someone else's intellectual property; do not commit it.

---

## Troubleshooting

| Problem | Likely cause | Fix |
| --- | --- | --- |
| Chart does not appear in the list | No `*.rbchart.json` in the folder, or folder is not under `persistentDataPath/charts/`. | Check the folder layout and click **Refresh**. |
| Preview fails to load audio | Audio file is missing or `audioFile` name does not match. | Verify the audio file exists in the chart folder and the filename matches `meta.audioFile` exactly. |
| Notes are off-sync | Wrong `audioOffsetMs`. | Place a tap at tick 0 and adjust `audioOffsetMs` in small steps. |
| Results say **OUTSIDE TARGET** | Slow frames, clock drift, or a missed note in that run. It is not a chart error. | Close other programs and preview the same section again. Do not change `audioOffsetMs` or the note ticks because of this line. |
| The list shows the folder name and "cannot be read" | The game cannot read the chart. | Select the chart and read the message below **Check**. It gives the field or the note index. Compare the chart against the reference above. |
| `ChartParser` throws an exception | JSON syntax error, a missing field, or a bad value: `x` not between `0.0` and `1.0`, `zone` not `0`, `1`, or `2`, or `durationTicks` not above `0`. Note indexes start at 0. | Fix the field in the message. Remove all comments (`//` and `/* ... */`). |
| The notes start on the beat and then move away | Wrong BPM, or a tempo change at the wrong tick. | Calculate the BPM again. See [Audio offset](#audio-offset). |
| A duel ends before the song | HP too low for the number of notes. | See [Choose the HP values](#choose-the-hp-values). |

---

## File layout example

```text
persistentDataPath/charts/my_song/
    my_song.rbchart.json
    beat.wav
```

`my_song.rbchart.json`:

```json
{
  "version": 1,
  "meta": {
    "title": "My Song",
    "artist": "Me",
    "charter": "Me",
    "audioFile": "beat.wav",
    "difficulty": "EASY",
    "level": 1
  },
  "timing": {
    "ppq": 480,
    "audioOffsetMs": 0,
    "bpmChanges": [ { "tick": 0, "bpm": 120.0 } ]
  },
  "notes": [
    { "tick": 480, "type": "tap", "x": 0.5 }
  ]
}
```

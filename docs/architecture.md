# Architecture

## Overview

The simulator is split into three layers:

- **`Core/`** — pure C#, Unity-agnostic. Parser, timing conversion, judgment, and scoring. Covered by EditMode tests.
- **`Audio/`** — DSP-clock audio scheduling and timekeeping (`AudioPlayback`, `SongClock`, `Metronome`).
- **`Gameplay/`** and **`UI/`** — Unity `MonoBehaviour`s that drive scenes, render the playfield, capture input, and load charts.
- **`Editor/`** (Editor-only) — Authoring helpers: `ChartAuthoringTools`, `ChartPreviewWindow`, and the `Reflec Beat / Chart Preview` menu item.

```text
Chart (Core)
├── Meta, Timing, Notes, Rival
└── TimingConverter.ApplyTimes()   # tick → seconds

RivalConfig (Core)
└── Optional duel settings: accuracy, rival HP, player HP

DuelState (Core)
└── HP bars, Just Reflect gauge, outcome resolution

CpuRival (Core)
└── Deterministic judgment schedule for rival notes

ChartWriter (Core)
└── Write() / ToJson()             # Chart → *.rbchart.json

ChartSection (Core)
└── GetNotesInRange()              # filter notes by [start, end) seconds

Judge (Core)
├── JudgeTouch()                   # tap / press grades
├── JudgeRelease()                 # long-note tail grades
└── Worse()                        # combine head + tail

Score (Core)
└── Apply(grade) → total / combo / achievement rate

AudioPlayback / SongClock (Audio)
└── Schedule() / Tick()            # dspTime-based clock

ContentBootstrapper (Gameplay)
└── Copies StreamingAssets/charts/* → persistentDataPath/charts/

ChartRepository (Gameplay)
└── Discovers chart folders with *.rbchart.json

ChartSelectController + ChartSelectUI (Gameplay / UI)
└── Lists charts, loads selected chart+audio into ChartSession

GameController (Gameplay)
├── Reads ChartSession (chart + audio clip + autoplay flag)
├── Schedules music
├── Spawns NoteObjects (player and rival)
├── Processes autoplay touches/releases
├── Judges real touches from TouchInput
├── Drives CPU rival judgments in duel mode
├── Handles Just Reflect activation
├── Pauses, and continues after a count-in
└── Drives GameplayUI / DuelUI / PauseUI / ResultsUI

NoteObject (Gameplay)
└── Visual state + position update for one note (player or rival)

PlayfieldRenderer (Gameplay)
└── Spawn / judgment-line positions and top-zone layout

TouchInput (Gameplay)
└── Captures touches/mouse, forwards TouchData with dspTime
```

## Core scripts

### `NotePath.cs` and `NotePathPlanner.cs`

A note moves like a puck in air hockey. `NotePath` is its sideways motion: a line at a constant speed that reflects off the walls. `NotePathPlanner` selects the path of each note when a song starts:

- A player note comes from where the rival hit the last note, and a rival note leaves from where the player hit the last note. If there was no such note, the place changes with each 4 beats.
- One of three taps bounces off one wall. Only a tap with no other note in the 0.3 seconds before and after it can do this, and it hits the wall in the first two thirds of its path. Gold taps bounce off both walls.
- One of two long notes comes at a large angle. A long note does not do this if its bar would be across a circle that the player must hit during the hold.
- Linked taps move in parallel and do not bounce, so that the line between them keeps its angle.
- Notes that arrive together move in parallel, so that their paths do not cross.
- `vertical` and `bigbang` notes do not move sideways.

If **Note paths** is **Straight**, `NotePathPlanner.PlanStraight` gives each note a straight path instead. The Just Reflect shot still bounces.

The paths are visual only. Judgment uses the `x` and the time from the chart. The result depends only on the chart and the note speed, so a song looks the same each time.

### `NoteLinks.cs`

Finds the player taps that have a line between them: taps on the same spot (0.5 seconds or less), and quick taps to a spot near it (0.36 seconds or less). Gold taps, other note types, and notes that arrive together have no links. `NoteObject` draws the line. A link is visual only and is not chart data.

### `ChartParser.cs`

Parses `*.rbchart.json` into a `Chart` object. Validates the schema from `DESIGN.md` §3.4 and throws `RbChartException` on malformed input.

### `TimingConverter.cs`

Walks the BPM map and computes each note's absolute `TimeSec`. Also computes `EndTick` and `EndTimeSec` for long notes.

### `Judge.cs`

Implements the judgment rules for all note types:

- `tap` / `vertical` / `top` / `bigbang`: single timing window.
- `long`: head press + tail release; final grade is the worse of the two.
- `top`: matched by horizontal zone (`zone: 0|1|2`), so a tap does not have to be exactly on the circle.
- `TouchLayer`: a touch on the line cannot hit a `top` note, and a touch on the circles hits only `top` notes. `PlayfieldRenderer.ScreenToLayer` finds the layer. The border is halfway between the line and the circles.
- `bigbang`: any touch in the time window counts. X and the layer are ignored.

### `Score.cs`

Tracks total score, current combo, max combo, and achievement rate. `JUST/GREAT/GOOD/MISS` values come from `Constants`.

### `RivalConfig.cs`

Optional chart-level duel configuration: CPU `Accuracy`, rival HP, and player HP. `ChartParser` validates the block; `ChartWriter` omits it when it matches the defaults.

### `DuelState.cs`

Pure C# state machine for the single-player duel layer. Tracks player HP, rival HP, Just Reflect gauge, and the final `DuelOutcome`. Applies gauge gain on player judgments, player damage on misses and CPU hits, and reflect damage when the gauge is full.

### `CpuRival.cs`

Deterministic CPU rival. At construction it builds a time-sorted judgment schedule from all rival notes, using a per-note seeded random roll to choose JUST/GREAT/GOOD based on `RivalConfig.Accuracy`. `Process(songTime, callback)` consumes due judgments each frame so the CPU stays locked to the song clock.

## Gameplay scripts

### `GameController.cs`

Central gameplay loop. Responsibilities:

1. Load chart/audio from `ChartSession`, falling back to a built-in demo chart if the session is empty.
2. Apply timing conversion to notes.
3. Schedule music playback via `AudioPlayback.Schedule`.
4. Spawn notes `approachTime` before their hit time (both player and rival notes).
5. Process autoplay input if enabled.
6. Judge touches from `TouchInput`.
7. Detect missed notes.
8. Drive the CPU rival and Just Reflect gauge when a duel chart is active.
9. Update `GameplayUI`, `DuelUI`, and show `ResultsUI` when the chart finishes.

### `GameController.Pause.cs`

The pause part of `GameController`. `Pause()` stops the music and keeps the time since the song start, from the audio clock. `Resume()` makes a `ResumePlan` (`Core/`), schedules the music at the end of a 3-second count-in, and moves the song start by the length of the pause. Until then, the notes do not move. If the finger of a held long note goes up during the pause, the player can hold the note again in the count-in. If not, the note is a MISS.

`PauseUI` has the button, the menu, and the count-in. The Android back button (the Escape key) and `OnApplicationPause` also pause the song.

### `NoteObject.cs`

Visual representation of a note. Initialized with its note data and playfield reference, then updated each frame to move along its `NotePath` toward the judgment line. Rival notes travel in the opposite direction and are tinted red; gold notes are tinted yellow.

### `ReflectShot.cs`

The gold puck that goes from the last player hit to the rival's line when the player uses Just Reflect. It bounces off one wall, and is behind the notes. The song time moves it. The damage counts when the player presses the button, but the HP bar of the rival goes down when the shot lands. **Dim** makes the shot weaker, and **Hide** does not show it.

### `WallSparks.cs`

A short spark on the side wall at the place where a note or a Just Reflect shot hits it. The trails are short, so the spark shows the bounce. `PlayfieldRenderer` owns the sparks, and the song time moves them. They are visual only.

### `HitBurst.cs`

A flash, a beam, and rays where the player hits a note. The size and the color show the grade. The beam goes up, so that the player can see it above the finger, and it is behind the notes. It makes its two sprites in code. The song time moves the bursts, so they stop during a pause. A miss shows the ring of `HitFeedbackEffect` instead. Rival hits have no burst.

### `PlayfieldRenderer.cs`

Defines the playfield geometry: spawn position for a given normalized X, judgment-line position, and the three top-note zones. If the song has rival notes and **Rival notes** is not **Hide**, `ShowRivalSide()` adds the red line and circles of the rival. Player notes then start at that line, and it flashes when the rival hits a note.

On a tablet, the playfield is 7 units wide, and the notes and the circles are smaller. The notes thus have a longer way to go for the width of the playfield. On a phone, the playfield stays 10 units wide, because small notes are hard to touch. `UseSizeForScreen()` selects the size from the shape of the screen, with the same limit as `ChartSelectLayout`. The touch area of a note is a fraction of the width, so it changes with the playfield.

### `TouchInput.cs`

Captures touch (Enhanced Touch Support) and mouse input, normalizes screen X to `[0, 1]`, and records DSP time for each touch begin/end. Emits `TouchData` events.

### `ChartLoader.cs` and `AudioLoader.cs`

Load a chart folder asynchronously: parse JSON, apply timing, and load the audio clip via `UnityWebRequestMultimedia.GetAudioClip` so Android paths work. `ChartLoader` also validates that the audio path stays inside the `charts` folder. The music can be in a folder next to the chart folder, so that charts can share it.

### `ChartSession.cs`

Static container used to pass the selected chart, audio clip, and autoplay flag from `ChartSelectScene` to `GameplayScene`. For editor previews it also stores the `IsPreview` flag and `[PreviewStartSec, PreviewEndSec)` range so `GameController` can play a section.

### `ContentBootstrapper.cs`

Runs on first launch (or when its version marker is stale, a file is missing, or a bundled chart is an old version that nobody edited) and copies the bundled charts and their music from `StreamingAssets/charts/` into `Application.persistentDataPath/charts/`. An old chart is replaced together with its music, and the music is copied first. If a copy fails, it stops, and the next start tries again. The charts of a song share the music in `signal-drift-music/`, `lantern-waltz-music/`, `night-relay-music/`, or `morning-kites-music/`. After an update, the old copies of that music are deleted if no chart uses them and the player did not change them. The "M2 Demo" song is not bundled now: its installed folder is deleted, but only if the player did not change or add a file in it. Uses `UnityWebRequest` on Android.

### `ChartRepository.cs`

Discovers chart folders under `Application.persistentDataPath/charts/` that contain at least one `*.rbchart.json` file.

### `SongPack.cs`

Opens a zip file with songs from another person, checks it, and installs the songs. The rules of the file are in `DESIGN.md`, section 3.7. It writes only the charts and their music. It writes them to `charts.incoming/` first, so a damaged file or a full disk changes no installed song. It never changes a bundled song, and it does not replace the music that a different song uses. `SongPackExporter.cs` (editor only) makes the file.

### `AddSongsController.cs` + `AddSongsUI.cs` + `SongFilePicker.cs`

The **Add songs** button in the menu. `SongFilePicker` lets the player select a file, `SongPack` checks it, `AddSongsUI` shows the songs or the error, and the controller installs the songs after the player agrees. Then the menu selects the first new song.

On Android, `Assets/Plugins/Android/SongFilePicker.java` opens the file picker of the system and copies the selected file to the cache of the app. The app needs no permission for this. The controller deletes the copy when the panel closes. In the editor, the picker is a normal file window.

### `InstalledSongs.cs`

Tells which songs the player added, and removes them. It deletes the chart, and the music if no other chart uses it. It never deletes a bundled song, a file of a different type, or a file outside the folders of the player. `AddSongsController` asks the player first, and deletes the high score after the removal.

### `SongListEntry.cs`

Reads the title, artist, and level of each chart folder, and puts the easiest song first. Songs with the same level are in the order of their titles. A chart that cannot be read is last, with its folder name.

### `ChartSelectController.cs` + `ChartSelectUI.cs`

Populate the song list with one card per discovered chart, plus the play settings (note speed, autoplay, rival notes, sync check). A tap on a card selects it, and the Play button starts it. Then the controller persists the current options via `SettingsStore`, loads the chart/audio into `ChartSession`, and loads `GameplayScene`. Chart labels include the stored best grade and achievement rate from `HighScoreStore`.

`ChartSelectLayout` changes the menu for short screens, such as a phone in landscape: the settings panel moves up, and **Calibrate** moves above the song list, next to **Add songs**. **Remove** is visible only when an added song is selected. A tablet keeps the layout of the scene.

### `SettingsStore.cs`

Persists user-facing gameplay settings (approach time, rival view, autoplay, sync check) to a JSON file under `Application.persistentDataPath`. Loaded by `ChartSelectUI` on startup and saved when a chart is selected.

### `HighScoreStore.cs`

Persists the best result for each chart to a JSON file under `Application.persistentDataPath`. Saves a result only when it beats the existing entry by achievement rate or, on a tie, by max combo. Used to annotate chart-select labels and can be surfaced on the results screen.

### `CalibrationController.cs` + `CalibrationUI.cs`

Calibration scene: plays a metronome, captures tap deltas, stores an input offset in `CalibrationStore`, and proceeds to `ChartSelectScene`.

## UI scripts

### `GameplayUI.cs`

Updates score, combo, and judgment text during gameplay.

### `ResultsUI.cs`

Displays the final grade, score, max combo, and achievement rate when a chart finishes. In duel mode it also shows a colored WIN / LOSE / DRAW outcome. Provides Retry (reloads `GameplayScene`) and Back (returns to `ChartSelectScene`) buttons so the player can keep the loop tight.

### `DuelUI.cs`

HUD for the single-player duel layer. Shows player HP, rival HP, and the Reflect button. The ring around the button is the Just Reflect gauge. Hidden when the chart has no rival. Fires `OnReflectRequested` when the button is pressed, which `GameController` routes to `DuelState.ActivateJustReflect()`.

### Look and layout

`DefaultVisualTheme.cs` has all the colors. `Assets/Editor/SceneUi.cs` makes the layout, and `M1SceneBuilder` puts it into the scenes and prefabs. After a change to one of these, run `Reflec Beat / Build M1 Scenes`. The UI scripts only change text, values, and states.

A note has a body and a center mark. The mark and the trail have the color of the owner (blue for the player, red for the rival). The shape shows the type. `DefaultVisualTheme.ColorForBody` gives the color of the body.

A long note has a bar in place of the trail. The far end of the bar gets to the line at `EndTimeSec`. The bar is bright during the hold, and dim if the player missed the start.

`NoteObject` draws the trail: each dot is at the place where the note was a short time ago. The trail is visual only. It comes from the same song time as the note, and has no effect on judgment.

## Authoring and preview

M3 adds an editor-only authoring workflow. The components are:

### `ChartWriter.cs`

Serializes a `Chart` back to `*.rbchart.json`. It validates required fields, sorts notes and BPM changes by tick, omits derived times, and uses invariant culture so files round-trip cleanly.

### `ChartSection.cs`

Pure helper that returns the notes whose head time lies inside `[startSec, endSec)`. `GameController` uses this to limit preview playback to a section.

### `ChartCheck.cs` and `ChartStats.cs`

Pure helpers for authors. `ChartCheck.FindProblems` returns the places that two hands possibly cannot play, ticks that are not on the grid, and duels with bad HP values. It tries each choice of hands, so it reports a step only if no hand can make it. `ChartStats` counts the notes and finds the busiest 4 seconds. The game does not use them.

### `ChartReport.cs`

Reads one chart folder for the Chart Preview window: the chart, its check, or the reason that it cannot be read.

### `ChartAuthoringTools.cs`

Static editor helpers that create a chart folder under `Application.persistentDataPath/charts/<name>/`, copy in an audio file, and write a starter JSON via `ChartWriter`.

### `ChartPreviewWindow.cs`

`EditorWindow` at **`Reflec Beat / Chart Preview`**. It lists discovered chart folders, shows the check of the selected chart, lets the author set a preview start time and duration, and launches `GameplayScene` in Play mode for that section. It temporarily disables domain reload so the static `ChartSession` survives entering Play mode.

See [`authoring.md`](./authoring.md) for the user-facing guide.

### Preview data flow

1. Author selects a chart and range in `ChartPreviewWindow`.
2. `ChartLoader.LoadAsync` parses the JSON and loads the audio clip.
3. `ChartSession.SetPreview(chart, clip, startSec, endSec)` stores chart, clip, range, and turns autoplay on. The window then writes the **Autoplay** and **Sync Check** toggles onto `ChartSession`. **Sync Check** needs autoplay, so the window turns it off when **Autoplay** is off.
4. `GameplayScene` enters Play mode; `GameController.Start()` detects `ChartSession.IsPreview`.
5. `GameController` filters notes with `ChartSection.GetNotesInRange`, schedules audio from `PreviewStartSec`, and offsets `_audioOffsetSec` so the existing judgment formula stays correct.
6. Autoplay, or the author, hits the player notes in the section. When **Sync Check** is on, `ResultsUI` shows the `SyncReport` line (`WITHIN TARGET` or `OUTSIDE TARGET`). Rival notes are not part of that line. The line measures how late the game handled each autoplay hit against the note's own chart time, and the clock drift. The chart offset is in both sides of that comparison, so the line cannot find a wrong `audioOffsetMs` or a wrong tick.

## Data flow

1. **First launch**: `ContentBootstrapper` copies the bundled songs to persistent storage.
2. **Calibration**: player taps beats; offset is saved to `CalibrationStore`.
3. **Chart select**: `ChartRepository` lists charts; `ChartSelectController` loads the chosen one into `ChartSession`.
4. **Gameplay**: `GameController` schedules audio, spawns notes, judges input, drives the CPU rival and Just Reflect gauge in duel mode, and updates UI.
5. **Results**: `ResultsUI` shows the final `Score` and, for duel charts, the `DuelOutcome`.

## Test coverage

EditMode tests live in `Assets/Tests/EditMode/`:

- `SongClockTests` — DSP-clock smoothing and snap behavior.
- `TimingConverterTests` — BPM changes and tick-to-seconds conversion.
- `JudgeTests` — all note types and long-note release windows.
- `ScoreTests` — scoring and combo behavior.
- `ChartParserTests` — valid charts, invalid JSON, missing fields, and every note type.
- `SongListEntryTests` — the order of the song list, and charts that cannot be read.
- `ChartWriterTests` — round-trip serialization, derived-field omission, sorting, and validation.
- `ChartSectionTests` — filtering notes by preview range.
- `DuelStateTests` — gauge gain, damage, reflect activation, and outcome resolution.
- `CpuRivalTests` — deterministic scheduling, grade distribution, and ignoring player notes.

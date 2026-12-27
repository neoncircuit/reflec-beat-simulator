# Reflec Beat Simulator

A fan-made, clean-room rhythm game for Android tablets inspired by Konami's *Reflec Beat* (2010–2020). Notes glide toward a judgment line and are tapped the instant they cross it. The entire product depends on one feeling: **taps landing exactly on the beat.**

## Status

- **M0 — Calibration spike**: complete (editor scenes wired, device verification pending).
- **M1 — Playable baseline**: complete (tap notes, judgment, scoring, results).
- **M2 — Chart support**: complete (JSON chart loader, all note types, chart select UI, autoplay).
- **M3 — Authoring**: complete. Hand-authoring workflow with in-Unity preview (`Reflec Beat / Chart Preview`). See `docs/authoring.md`.
- **M4 — Single-player vs CPU rival**: complete. Optional `rival`/`gold` notes, deterministic CPU rival, Just Reflect gauge, HP bars, and duel outcome.
- **M5 — Game feel & visual clarity pass**: complete. Approach-time / rival-visibility options, object pooling, sync-trust harness, calibration nudge, hit feedback polish, and clearer results.
- **M6 — Persistence & session flow**: complete. Saved gameplay settings, per-chart high scores shown in chart select, and Retry/Back navigation from results.
- **M7 — Visual feel & transitions**: complete. Chart-select redesign, scene/UI transitions, note visibility and hit feedback polish.
- **Original visual identity**: complete. The "Afterimage" look: dark surfaces, and notes that leave a trail of light. One look for all screens. Inspired by Reflec Beat's gameplay concept — not a Konami visual clone.
- **M8 — Device verification & build hardening**: build half complete. Locked Android settings (package name, IL2CPP/ARM64, LandscapeLeft, Best-latency DSP), reproducible signed-APK pipeline (`./scripts/build-android.sh`, see `docs/build-and-sign.md`), headless EditMode runner (`./scripts/run-editmode-tests.sh`). The Android checks started on 2026-12-23 (`docs/device-verification.md`). The checks that need a tablet wait for a device.

## Legal note

This project reimplements the gameplay concept only. It does **not** include any Konami copyrighted music, charts, artwork, fonts, or code. Presentation assets (palette, note shapes, UI) are original. The bundled charts and their audio are original generated content. Konami is credited as the original designers of Reflec Beat; credit is not a license. If you want to recreate official Reflec Beat patterns, you must obtain the rights or create original content.

## License

- **Code, and all other files:** [MIT](./LICENSE).
- **Outfit font** in `Assets/Fonts/`: [SIL Open Font License 1.1](./Assets/Fonts/OFL.txt),
  by The Outfit Project Authors.
- **Music and charts:** [CC BY 4.0](./LICENSE-CC-BY-4.0). This is
  `Assets/StreamingAssets/charts/` and `Assets/Audio/PlaceholderBeat.wav`. If you
  share them, give credit, for example: "Music and charts from Reflec Beat Simulator
  by neoncircuit, CC BY 4.0". Also give a link to the license, and say if you
  changed them.

These licenses do not give rights to the names or trademarks of Konami, or to
Unity and its packages. Charts that you make with the game are your own.

## Requirements

- [Git](https://git-scm.com/)
- [Unity Hub](https://unity.com/download), with a Unity account. The free Unity
  Personal license is sufficient.
- Unity Editor **2022.3.62f3** (2022.3 LTS). A different version changes the
  project files when it opens the project.
- Only to build an APK: the **Android Build Support** module, with **OpenJDK** and
  **Android SDK & NDK Tools**. Add it in Unity Hub (**Installs**, then **Add
  modules**).

You do not need an Android device to play. The game runs in the Unity Editor, and
mouse clicks work as touches.

## Get started

### 1. Get the project

```sh
git clone https://github.com/neoncircuit/reflec-beat-simulator.git
```

On Windows, clone to a Windows drive (for example `D:\`), not into the WSL file
system. The Windows editor is slow on WSL folders.

### 2. Open it in Unity

1. In Unity Hub, click **Add** (or **Open**), and select the
   `reflec-beat-simulator` folder.
2. If Unity Hub asks for the editor version, install **2022.3.62f3**.
3. Open the project. The first import takes some minutes.

The scenes and prefabs are in the repository, so you do not have to make them.
Only after you change the look (`M1SceneBuilder.cs` or `SceneUi.cs` in `Assets/Editor/`, or
`DefaultVisualTheme.cs`), make them again with **`Reflec Beat / Build M1 Scenes`**. This replaces changes that you made to the
scenes by hand.

### 3. Play a chart

1. Open `Assets/Scenes/ChartSelectScene`, and press **Play**.
2. The list shows seven charts. If it is empty, see
   [Troubleshooting](#troubleshooting).
3. Set **Autoplay** to **On**, select **Tutorial - First Steps**, and click the yellow
   **Play** button. Watch the game hit each note.
4. Set **Autoplay** to **Off**, and play the tutorial yourself.
5. Then try **Signal Drift (Easy)**, and then **Signal Drift**. They are duels against a CPU
   rival. **Signal Drift (Hard)** needs two hands.

### 4. Calibrate

Do this if your hits feel early or late by the same time.

1. In the song list, click **Calibrate timing**.
2. Tap on each click of the metronome, until **Done** shows.
3. The game saves the result. Click **Done** to go back to the song list.

The game needs 16 taps. The metronome plays until you have them, so you can miss a
click. If your taps were not even, click **Retry**.

### 5. Build for Android (optional)

**Reproducible signed APK (recommended)** — see `docs/build-and-sign.md`:

```sh
export RB_KEYSTORE_PATH=... RB_KEYSTORE_PASS=... RB_KEYALIAS_NAME=... RB_KEYALIAS_PASS=...
./scripts/build-android.sh   # → Build/Android/reflec-beat-simulator.apk
```

This regenerates the scenes, applies the locked player settings
(`Reflec Beat/Apply M8 Build Settings`: package `com.neoncircuit.reflecbeat`,
IL2CPP/ARM64, LandscapeLeft, Best-latency DSP), signs the APK, and fails if any
locked setting has drifted.

**Manual editor build**:

1. Go to **File > Build Settings**.
2. Switch platform to **Android**.
3. Confirm these scenes are in **Scenes In Build**:
   - `CalibrationScene`
   - `ChartSelectScene`
   - `GameplayScene`
4. Run **Reflec Beat > Apply M8 Build Settings** to apply the locked player settings.
5. Connect an Android device with USB debugging enabled.
6. Click **Build And Run**.

## How to play

**Screen:** hold the device in landscape orientation (sideways). The game does not turn to
portrait. A tablet is best, because the notes and the circles are larger. On a phone, landscape
is the recommended orientation.

Notes move toward the judgment line. Hit each note when it reaches the line.

The playfield has two layers: the line, and the three green circles above it. A tap
hits only the notes on its own layer. The border is halfway between the circles and
the line.

| Note | How it looks | What to do |
| --- | --- | --- |
| Tap | A round note with a dot | Tap it at the line. It comes at an angle, and can bounce off a wall |
| Long | A square note with a bar behind it | Press at the line, and hold. It can come at a large angle. Release when the end of the bar gets to the line |
| Vertical | A round note with a bar | Tap it at the line. It falls straight down |
| Top | A green circle with a triangle | Tap its circle: left, center, or right |
| Big bang | An orange note | Tap anywhere |
| Gold tap | A gold note with a dot | Tap it at the line. It bounces off both walls, and fills the gauge faster in a duel |

A line between taps shows a group: taps on the same spot, or quick taps that go to
the next spot. Tap each note.

The center of a note and its trail show the owner: blue is you, and red is the rival.

**Grades:** JUST is within 33 ms of the correct time, GREAT is within 66 ms, and GOOD
is within 100 ms. A note that you do not hit in
that time is a MISS. Each hit makes a burst of light. A better grade makes a larger burst.

**Duel:** a chart with rival notes is a duel. The CPU plays the notes that move
away from you, and each of its hits takes some of your HP. Your own hits fill the
gauge. The gauge is the ring around the **Reflect** button.
When the button turns yellow, press it to send a gold puck that damages the rival. The duel ends
when one side has no HP, or when the song ends.

**Pause:** press the button below your score, the back button on Android, or Escape
on a keyboard. **Resume** counts 3-2-1 before the song continues. If you were
holding a long note, put your finger on it again before the count ends. A run with
a pause can still set a high score.

**Play settings in the song list:**

- **Autoplay:** the game plays the notes. It does not save a high score.
- **Sync check:** autoplay, and a line about the timing on the results panel.
- **Rival notes:** **Show**, **Dim**, or **Hide**. **Dim** makes the notes, the line, and the
  circles of the rival weaker. **Hide** does not show them. The duel is the same.
- **Note paths:** **Angled** or **Straight**. **Straight** makes each note go directly to
  its target, without angles and bounces. Use it to learn a song. The timing and the
  score are the same.
- **Note speed:** the time that a note takes to reach the line. A smaller value is
  faster.

## Make your own chart

You need no code: a chart is a text file and a music file. Follow "Worked example:
your first chart" in [`docs/authoring.md`](./docs/authoring.md). The guide also has
the full format, and help to find the tempo of your own music.

## Project structure

```text
Assets/
  Scripts/
    Audio/            # DSP-clock audio: AudioPlayback, SongClock, Metronome
    Core/             # Pure C#: Chart, Note, TimingConverter, Judge, Score, ChartParser
    Gameplay/         # Unity behaviours: GameController, NoteObject, PlayfieldRenderer,
                      #   TouchInput, ChartLoader, ChartRepository, ContentBootstrapper,
                      #   CalibrationController, ChartSelectController
    UI/               # GameplayUI, ResultsUI, ChartSelectUI, CalibrationUI
  Scenes/             # CalibrationScene, ChartSelectScene, GameplayScene
  Prefabs/            # Note prefabs generated by the editor tool
  StreamingAssets/
    charts/           # Bundled charts + audio (tutorial, lantern-waltz, signal-drift,
                      #   night-relay, and morning-kites), copied to
                      #   the device on first launch
  Tests/EditMode/     # Unit tests for Core systems
```

## How chart loading works

At runtime charts are read from the device:

```text
Application.persistentDataPath/charts/
  <chart-folder>/
    song.rbchart.json
    audio.ogg (or .wav)
```

On first launch, `ContentBootstrapper` copies the bundled charts from `Assets/StreamingAssets/charts/` into that folder: a tutorial that introduces each note type, "Lantern Waltz", a slow song without a rival, "Signal Drift", a duel with a tempo change, and "Night Relay", a fast duel at 170 BPM. Each of these three songs has an easy, a medium, and a hard version. "Morning Kites" is a song without a rival that teaches hard charts, and it has a medium and a hard version. To add your own charts, place a folder with a `*.rbchart.json` file and its referenced audio file in `persistentDataPath/charts/`. Charts can also share one audio file (see `docs/authoring.md`).

The chart format is documented in `DESIGN.md` §3 and the step-by-step authoring guide is in [`docs/authoring.md`](./docs/authoring.md).

## How it works

- **Music sync**: Audio is scheduled with `AudioSource.PlayScheduled(AudioSettings.dspTime + delay)`. All note timing is measured against the audio DSP clock via `SongClock`.
- **Spawning**: Notes are spawned `approachTime` seconds before their hit time.
- **Movement**: `NoteObject` updates its position each frame based on elapsed song time.
- **Input**: `TouchInput` captures touch/mouse and forwards `TouchData` (touch ID, normalized X, DSP time) to `GameController`.
- **Judging**: `Judge` evaluates taps/releases against the closest unjudged note using timing windows from `Constants`.
  - `JUST`: ±0.033s
  - `GREAT`: ±0.066s
  - `GOOD`: ±0.100s
  - `MISS`: beyond `GOOD` or unhit
- **Scoring**: `Score` tracks total, combo, and achievement rate; `ResultsUI` displays them.
- **Autoplay**: When enabled from the chart-select screen, `GameController` synthesizes perfect touches/releases for every note.
- **Duel mode**: Charts with `rival` notes activate a single-player duel. The CPU rival judges rival notes on the song clock, the player builds a Just Reflect gauge from hits, and a full gauge lets the player strike back. The result is shown on the results screen.

## Troubleshooting

### Chart list is empty

1. Make sure `ChartSelectScene` contains a `ContentBootstrapper` GameObject with the `ContentBootstrapper` script.
2. Check the Console for bootstrap errors. On Android, `StreamingAssets` must be read with `UnityWebRequest`, not `System.IO.File`.
3. Start `ChartSelectScene` again. The bootstrapper copies each bundled file that is missing. It also updates old bundled charts, but not the ones that you edited.
4. Verify that `Assets/StreamingAssets/charts/` contains the `tutorial`, `lantern-waltz`, `lantern-waltz-easy`, `lantern-waltz-hard`, `signal-drift`, `signal-drift-easy`, `signal-drift-hard`, `night-relay`, `night-relay-easy`, `night-relay-hard`, `morning-kites`, and `morning-kites-hard` folders, each with a `*.rbchart.json` file. The music is in `tutorial`, `morning-kites-music`, `night-relay-music`, `lantern-waltz-music`, and `signal-drift-music`.

## Tuning

- `Assets/Scripts/Core/Constants.cs` — judgment windows, PPQ, approach time.
- **Note speed** in the song list — how long notes take to reach the judgment line. The values are in `Constants.ApproachTimeOptions`.
- `CalibrationStore` — input offset stored in JSON under `Application.persistentDataPath`.

## Next steps

Develop and judge feel in the Unity Editor. The Android checks are in
`docs/device-verification.md`. See `PRODUCT.md` for the roadmap,
`tasks/current_sprint.md` for the current work, and `tasks/todo.md` for the backlog.

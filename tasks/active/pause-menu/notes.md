# Notes: Pause menu

## Decisions

- The count-in is 3 seconds. The notes do not move during it.
- A run with a pause can set a high score.
- **Retry** and **Choose a song** act immediately, and do not save the run.
- The player can hold a long note again in the count-in. If not, it is a MISS.
- A pause in the release window of a held note completes the note.

## Checks (Linux Editor, by a script)

- Autoplay, "Signal Drift" from 33 s to 46 s, with pauses before the music, in a
  held note, in a count-in, and immediately before the tempo change. After each
  pause, the position of the music and the song time agreed to 0.0 ms. All 27
  notes were JUST.
- This compares two numbers in the engine. It does not measure the sound.

## Open

- Android sends the back button as the Escape key, and calls
  `OnApplicationPause` when the player opens another app. Examine both on a device.
- If the finger that holds a long note also presses the pause button, the note is
  released before the pause.
- **Sync Check** records a clock drift of 100 ms or more while the scene loads,
  also without a pause. The result can thus be **OUTSIDE TARGET** for a good run.

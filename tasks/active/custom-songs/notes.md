# Notes: Custom songs

- A song file is a zip with the same folders as the `charts` folder. The rules are in
  `DESIGN.md`, section 3.7. The code is in `SongPack.cs` and `SongPackExporter.cs`.
- A song file comes from another person, so the game does not trust it. `SongPackTests`
  has files with wrong paths, false sizes, damaged data, and very large charts.
- `ChartParser` now stops at 32 levels of brackets, and `ChartCheck` stops at 1000 problems
  with touches. Without these limits, a bad chart could stop the game.
- `ZipArchive` is part of .NET, so there is no new package. It was not run on a device yet.
- Part 2: on a phone, "Calibrate timing" is above the song list, where the tablet mock-up has
  "Add songs". The phone needs a different place.
- Part 3: a high score belongs to the path of a chart folder. When a song is removed or
  replaced, decide what happens to its high score.
- Not in this task: a chart editor on the device, cover pictures, and an online library.

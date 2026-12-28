# Notes: Custom songs

- A song file is a zip with the same folders as the `charts` folder. The rules are in
  `DESIGN.md`, section 3.7. The code is in `SongPack.cs` and `SongPackExporter.cs`.
- A song file comes from another person, so the game does not trust it. `SongPackTests`
  has files with wrong paths, false sizes, damaged data, and very large charts.
- `ChartParser` now stops at 32 levels of brackets, and `ChartCheck` stops at 1000 problems
  with touches. Without these limits, a bad chart could stop the game.
- `ZipArchive` is part of .NET, so there is no new package. It was not run on a device yet.
- Part 2: on a phone, "Add songs" and "Calibrate timing" are both above the song list.
- `SongFilePicker.java` compiles in the Android build, but it was not run on a device yet.
  If Android closes the game while the picker is open, the player must start again.
- Part 3: a removed song loses its high score. A replaced song loses it only if the notes or
  the speed changed. A new title, level, or audio offset keeps the high score.
- A song counts as added if its folder does not have the name of a bundled song. This includes
  the folders that a person copied to the device by hand.
- Not in this task: a chart editor on the device, cover pictures, and an online library.

# Notes: "Afterimage" look

## Repaired

- Song cards were 16 units high, because they had no height for the list to use.
- Half of the score and combo text was off the screen.
- `GetComponent<T>() ?? AddComponent<T>()` does not work in the Unity Editor: the
  missing component is not a real null. Do not use `??` with Unity objects.
- The duel panel showed in charts without a rival.
- The calibration beat marker was behind the background.
- **Saved offset** did not change at the end of a calibration.

## Decisions

- A tap on a song selects it, and **Play** starts it. Before, a tap started it.
- The look is in the scenes, not in the UI scripts. See "Look and layout" in
  `docs/architecture.md`.
- The value in play is named "Score", because it starts at 0% and goes up.

## Gold notes

Gold notes that are not rival notes bounce off both walls. The owner asked for more on
2026-12-24. "Signal Drift" now has 13, and the review in the tutorial has 2.

## Air hockey

On 2026-12-25 the owner said that the game is like an air hockey simulator. Before, only
gold notes moved sideways, and all other notes fell straight down.

- `NotePathPlanner` selects the paths. See `docs/architecture.md`.
- The chart format did not change. `DESIGN.md` already said that the path is not chart
  data.
- Few taps bounce in fast songs: 7 of 66 in "Signal Drift", and 17 of 83 in "Lantern
  Waltz". To change this, use `BounceEvery` and `MinBounceGapSec`.
- `BounceMath` is deleted. `NotePath` does its work.

## Rival side

On 2026-12-25 the owner selected mock-up B: the rival has a line near the top of the
screen, and three circles that are smaller and dimmer than the player's circles.

- Songs without a rival do not show it.
- The owner said that rival notes can distract. **Rival notes** has three choices: **Show**,
  **Dim** (30% opacity, no flashes), and **Hide**. It replaces the **Hide rival** switch, and
  an old settings file keeps its choice.
- In a duel, a note has a path that is 8% shorter, so it looks slower. The approach time
  is the same.
- In a preview, rival notes go away at the line. Before, they stayed at the top.

## Trails, long notes, and wall sparks

On 2026-12-25 the owner approved shorter trails, some steep long notes, and a wall spark.

- A trail has a third of its old length, so that the Just Reflect shot is easier to see.
- The spark is our own design. Do not copy the effect of the original game.

## Linked notes

On 2026-12-25 the owner selected mock-up B: a line between taps on the same spot, and
between quick taps to a spot near it.

- Taps on the same spot are rare in our songs, so links for only those were not useful.
- The game finds the links. The chart format did not change.

## Straight notes

On 2026-12-26 the owner asked for a setting to learn a song without angles: **Note paths**,
**Angled** (default) or **Straight**. In a duel, a rival note can be in the same column as a
player note. The player can use **Dim** or **Hide** for this.

## Just Reflect shot

On 2026-12-25 the owner selected mock-up A: a gold puck that bounces off one wall.

- It is our own design. Do not copy the effect of the original game.
- A shot that ends the duel does not show, because the results open at once.
- The damage and the gauge are the same as before.

## Colors, shapes, and layers

The owner described the original game on 2026-12-24: line notes are red or blue for
the side, and circle notes are green with a red or blue triangle.

- Color shows whose note it is. Shape shows its type. The player is always blue.
- Rival circle notes go up from the line to the circles of the rival. "Signal Drift" has six.
- Long notes are square, and have a bar that shows how long to hold.
- The shapes are our own drawings from `M1SceneBuilder`. Do not copy original art.
- A tap hits only the notes on its layer. Before, only the horizontal position of a
  tap was used. The timing windows are not changed.

## Open

- On 2026-12-25 the owner asked for the judgment line to be slightly above the bottom, not
  at the bottom. It was at 10% of the screen height, but the walls stopped at the line,
  so it looked like the floor. Now the line is at 16%, the circles are at 34%, and the
  walls continue to the bottom of the screen. A note still needs the same time to reach
  the line.
- The border between the layers is halfway. A person must try it on a touch screen.

- A person must try to read the angles and the bounces, at each note speed.
- The frame rate on a tablet is not known. Each note draws 9 more sprites.

## Phone layout of the song menu

On a phone in landscape, the Play button covered some of the play settings. On 2026-12-26 the
owner approved a second layout for short screens, and recommended landscape for phones. The
tablet layout stays the same. The other screens fit on a phone. On a phone of 6.5 inches the
playfield is 68 mm wide, and a green circle is 8 mm. This was not tried on a real phone.

## Hit burst

On 2026-12-26 the owner selected version B (Beam) from a mock-up: a flash, a beam that goes up,
and short rays. JUST is the largest, then GREAT, then GOOD. A miss keeps the small ring, and
rival hits do not change, because the owner said that the rival can distract. The frame rate on
a device is not known.

## Size of the playfield

- On 2026-12-26 the owner said that the gameplay looks zoomed in. The playfield was wide and
  short: the distance between the two lines was 0.77 of its width.
- The owner selected version B from a mock-up. On a tablet, the distance is now 1.1 of the width.
  The notes are 20% smaller, and the player circles are 25% smaller.
- A phone keeps the old size, because the notes are only about 5 mm there.
- The shape of the screen selects the size, so a 16:9 window in the Editor shows the phone size.
- Nobody has touched the smaller notes on a device yet.

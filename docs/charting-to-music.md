# How to chart a song

[`authoring.md`](./authoring.md) tells you how to write the chart file. This guide
tells you how to decide which sounds get a note, and which note to use.

The rules with a link come from guides for other rhythm games, or from research.
The other rules are advice for this game. No person has tested them in play yet.

## The main idea

A chart is not a list of all the sounds in a song. The charter selects one part of
the music, and the player plays that part. When the player hits a note, a sound
that they can hear must be there.

## Work in this order

1. **Find the tempo and the offset.** See
   [Audio offset](./authoring.md#audio-offset). If they are wrong, all the notes are
   wrong.
2. **Divide the song into sections.** Write down the start of the intro, each verse,
   each chorus, the break, and the end. Most sections are 4, 8, or 16 measures.
3. **Select the part to follow in each section.** Use the part that a listener
   would sing or tap: usually the vocals or the melody. If there is no melody, use the
   drums. Follow two parts at most
   ([EX-XDRiVER guide](https://theblockiest.github.io/xdrv-charting-guide/patterns/general-practices)).
   Change the part at the start of a section or a phrase.
4. **Write the rhythm.** Put a tap on each sound that you selected. Do not think
   about positions yet.
5. **Remove notes until the difficulty is correct.** Keep the first beat of the
   measure and the strong sounds. Remove the weak sounds between the beats first.
6. **Select the note types and the positions.** See the tables below.
7. **Preview, play, and change.** Autoplay shows if a note is on a sound. Only a
   person can tell if the chart is fun.

## Too many notes, or too few

These two words are from the Beat Saber community
([ScoreSaber criteria](https://wiki.scoresaber.com/ranking/criteria/mapping-criteria.html)):

- **Overmapping:** a note is at a time where the part that you follow has no sound.
  Do not do this. The player hears that the note is wrong.
- **Undermapping:** the part has a sound, but the chart has no note. This is
  normal, and it is how you make an easy chart. Leave out the same sounds each time
  that a phrase repeats.

## Which note type for which sound

| Sound | Note | Reason |
| --- | --- | --- |
| A short sound | `tap` | The usual note. |
| A sound that continues for 2 beats or more | `long` | The hold ends when the sound ends. |
| Two sounds together, or a strong accent | Two `tap` notes at the same tick | Two hands feel stronger. Use them only for accents, and put them more than `0.15` apart in `x`. |
| A different instrument, or a high sound | `top` | The hand moves to a different layer. |
| A second instrument, or a phrase that must feel different | `vertical` | It falls straight down, and the other notes come at an angle, so it is easy to read. The hand does not slide. |
| The largest hit of a section | `bigbang` | Use it rarely. A tutorial can use more. |
| The last or strongest note of a phrase | `gold` on a tap | The bounce agrees with the end of the phrase. |

## Where to put the notes

- **Follow the melody.** When the pitch goes up, move in one direction. When it goes
  down, move back. "Signal Drift" puts low sounds on the left and high sounds on the
  right.
- **Repeat the positions when the music repeats.** The player then learns the
  phrase. To make a change, use the same shape in a mirror
  ([EX-XDRiVER guide](https://theblockiest.github.io/xdrv-charting-guide/patterns/general-practices)).
- **Give the hands time.** Use small steps for fast notes, and large steps after a
  rest.

## How many notes

Count the player notes and divide by the seconds from the first to the last note.

| Chart | Notes in each second |
| --- | --- |
| The easiest dance game charts, on average ([research paper](https://arxiv.org/abs/1703.06891)) | Less than 1 |
| Our "Tutorial" | 0.8 |
| Our "Signal Drift (Easy)" | 1.2 |
| Our "Lantern Waltz (Easy)" | 1.2 |
| Our "Morning Kites (Easy)" | 1.3 |
| Our "Night Relay (Easy)" | 1.3 |
| Our "Signal Drift", before the tempo change | 1.8 |
| Our "Lantern Waltz" | 2.0 |
| Our "Morning Kites", average | 2.0 |
| Our "Night Relay", average | 2.4 |
| Our "Night Relay", first chorus | 2.7 |
| Our "Signal Drift", after the tempo change | 2.9 |
| Our "Lantern Waltz (Hard)", average | 2.9 |
| Our "Morning Kites (Hard)", average | 3.0 |
| Our "Signal Drift (Hard)", average | 3.0 |
| Our "Night Relay (Hard)", average | 3.6 |
| Our "Signal Drift (Hard)", chorus | 4.1 |
| The limit of this game for one line of notes (200 ms apart) | 5 |
| Our "Night Relay (Hard)", last 4 measures | 5.1 |
| The hardest dance game charts, on average (same paper) | More than 7 |

A dance game uses the feet, so these are not equal levels. Use them only to compare.

- **Easy:** use one note for each beat, or fewer. The osu! rules for its Easy level
  also say this ([ranking criteria](https://osu.ppy.sh/wiki/en/Ranking_criteria/osu!)).
- **Medium:** add eighth notes, but only where the melody has them.
- **Hard:** use long groups of eighth notes, two notes together, and large steps.

The average does not show everything. Put a rest after each phrase, and make the
chorus busier than the verse. Do not put one difficult measure in an easy chart
([Cytoid guide](https://sites.google.com/site/cytoidcommunity/charting/the-general-guidelines-of-charting)).

## Example: one measure of "Signal Drift"

This is measure 3, the first measure after the count-in. An `x` is a sound or a note.

| Eighth note | 1 | & | 2 | & | 3 | & | 4 | & |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Bass drum | x | | x | | x | | x | |
| Snare | | | x | | | | x | |
| Hi-hat | | x | | x | | x | | x |
| **Melody** | x | | x | | x | | x | x |
| Easy chart | x | | | | x | | | |
| **The real chart (medium)** | x | | x | | x | | x | x |
| Too many notes | x | x | x | x | x | x | x | x |

- The real chart follows the melody. It ignores the hi-hat, although the hi-hat is a
  sound.
- The easy chart keeps beats 1 and 3, the strong beats.
- The last chart has notes where only the hi-hat plays. In the next measure the
  melody is the important part again, so the player does not know what to follow.

## How "Signal Drift" repeats

The first version had a melody that did not agree with its phrases, so the player could
not learn it. The song now has these sections. Each phrase is four measures:

| Measures | Section | What repeats |
| --- | --- | --- |
| 3 to 6, 7 to 10 | Verse | The same phrase two times, with a different last measure |
| 11 to 14, 15 to 18 | Bridge | The same melody, but the second time the positions are in a mirror |
| 19 to 22 | Break | Long notes, and then a rise to the tempo change |
| 23 to 26, 27 to 30 | Chorus | The same phrase two times |
| 31 | End | One `bigbang` |

- The rival answers in the rests of the player, or while the player holds a long note.
- The `gold` notes are at the ends of short phrases. The chorus has the most.
- No other player note occurs while the player holds a long note. The hard version uses
  the free hand.

## How the easy version was made

"Signal Drift (Easy)" uses the same music and the same rival. It keeps 59 of the 106
player notes. It adds no note, and moves no note:

1. Keep beats 1 and 3 of each measure. Remove all the notes between the beats.
2. Keep one more note where the music is stronger: at the end of the verse phrase, in the
   rise before the tempo change, and in the chorus.
3. Keep one of two notes together.
4. Do the same each time that a phrase repeats.
5. Calculate the HP again, because fewer notes fill the gauge more slowly. See
   [Choose the HP values](./authoring.md#choose-the-hp-values).

The songs in the game have one chart in each folder. An easy version is thus a different
folder, and the charts share one music file. See
[Share music between charts](./authoring.md#share-music-between-charts).

## How the hard version was made

"Signal Drift (Hard)" keeps all the 106 player notes, and adds 45. The music does not
change, so each new note must be on a sound that is already there:

1. Follow two parts. One hand plays the melody. The other hand plays the beat, which is
   the drums, or the bass in the break.
2. Make each new note a `vertical` on a beat. The player can then see which part it is. Do
   not add notes on the hi-hat.
3. Put a beat together with a melody note, most often on the snare (beats 2 and 4). There are
   35 pairs. The full chart has 4.
4. Tap the beat with the free hand during each long note.
5. Keep the rests after the phrases, where the rival answers.
6. Examine the hands. When a long note ends, the same hand cannot be on the other side of
   the screen at that moment. Two fingers must be sufficient at all times.

A person has not played it yet. The level (7) is thus only an estimate.

## The shape of a first hard chart

Two hard charts with the same average can feel different. A player who comes from a medium
chart needs time to start, and a rest before the most difficult part. Use this shape:

1. **Start easy.** The first phrase has the same notes as the medium chart.
2. **Go up in steps.** The verse is busier than the intro, and the chorus is busier than the verse.
3. **Give a real rest** before the last part. Use about half of the notes of the chorus. Long
   notes are good here: one hand holds, and the other hand has a few easy notes.
4. **Have one peak, and keep it short.** Less than 10 seconds is enough.
5. **Get most of the difficulty from two hands together**, not from fast notes for one hand. Two
   notes at the same tick are easier to read than two notes that are very near in time.

"Night Relay (Hard)" uses this shape. It keeps all 134 notes of the medium chart, and adds 68:

| Section | Notes in each second, medium | Notes in each second, hard |
| --- | --- | --- |
| Intro | 1.4 | 1.4 |
| Verse | 2.1 | 3.2 |
| First rise | 2.8 | 4.2 |
| Chorus | 2.7 | 4.0 |
| Break (the rest) | 0.9 | 1.9 |
| Second rise | 2.8 | 4.2 |
| Last chorus, first half | 2.8 | 4.2 |
| Last chorus, second half (the peak, 6 seconds) | 3.0 | 5.1 |

"Morning Kites (Hard)" is slower, and it teaches one thing in each part:

| Part | What the player learns | Notes in each second |
| --- | --- | --- |
| Intro | The melody alone | 1.4 |
| Verse, first half | A beat for the other hand, between the melody notes | 2.3 |
| Verse, second half | Two notes together | 2.9 |
| Chorus | The melody and the beat, with short groups of eighth notes | 3.5 |
| Break (the rest) | One hand holds, and the other hand taps | 1.7 |
| Build | Circles together with the line | 3.5 |
| Last chorus, first half | More of the beat | 3.9 |
| Last chorus, second half (the peak, 7 seconds) | All of it | 4.3 |

A person has not played these charts yet. The shape is thus advice, and the levels (8 and 6) are
estimates.

## Checklist

- [ ] Each note is on a sound of the part that you follow.
- [ ] The part changes only at the start of a section or a phrase.
- [ ] Phrases that repeat have the same rhythm and the same or mirrored positions.
- [ ] Each phrase has a rest after it.
- [ ] The chorus is busier than the verse.
- [ ] Two notes together, `gold`, and `bigbang` are only on strong sounds.
- [ ] The rules in
      [Notes that a player can hit](./authoring.md#notes-that-a-player-can-hit) are met.
- [ ] A person played the chart, not only Autoplay.

#!/usr/bin/env python3
"""Generate the bundled tutorial and demo charts with their original music.

One list of musical events makes both the audio and the chart, so each note is
on a sound. The output is deterministic. All music is original.

Usage: python3 scripts/generate-bundled-charts.py   (requires numpy)
"""
from __future__ import annotations

import json
import wave
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np

import morning_kites_music
import night_relay_music
from song_sounds import Row, slots_to_next

PPQ = 480
EIGHTH = PPQ // 2
MEASURE = PPQ * 4
SAMPLE_RATE = 32000
CHARTS_ROOT = Path(__file__).resolve().parent.parent / "Assets/StreamingAssets/charts"

# A minor, F, C, G: root MIDI notes, one chord for each measure.
CHORDS = [(45, (0, 3, 7)), (41, (0, 4, 7)), (48, (0, 4, 7)), (43, (0, 4, 7))]
# A minor pentatonic, low to high. The index also gives the x position.
SCALE = [69, 72, 74, 76, 79, 81, 84]


@dataclass
class Song:
    """A tempo map and the chart notes and sounds that are placed on it."""

    title: str
    folder: str
    difficulty: str
    level: int
    bpm_changes: list[tuple[int, float]]
    measures: int
    rival: dict[str, float] | None = None
    # Path of the WAV file from the chart folder. None gives a file in the chart folder. An installed game
    # does not replace a shared file, so give the file a new name when the music changes.
    music: str | None = None
    scale: list[int] = field(default_factory=lambda: SCALE)
    beats: int = 4
    # Finished 16-bit samples from a different script. None uses the sounds that are added to this song.
    samples: np.ndarray | None = None
    notes: list[dict] = field(default_factory=list)
    audio: np.ndarray = field(init=False)

    def __post_init__(self) -> None:
        """Allocate the audio buffer, with one second of tail after the music."""
        length = self.seconds(self.measures * self.beats * PPQ) + 1.0
        self.audio = np.zeros(int(length * SAMPLE_RATE))

    def seconds(self, tick: int) -> float:
        """Convert a tick to seconds with the tempo map."""
        total = 0.0
        for i, (start, bpm) in enumerate(self.bpm_changes):
            is_last = i + 1 == len(self.bpm_changes)
            end = tick if is_last else min(tick, self.bpm_changes[i + 1][0])
            if end > start:
                total += (end - start) / PPQ * 60.0 / bpm
        return total

    def add(self, tick: int, sound: np.ndarray) -> None:
        """Mix a sound into the audio at a tick."""
        start = round(self.seconds(tick) * SAMPLE_RATE)
        end = min(start + len(sound), len(self.audio))
        self.audio[start:end] += sound[: end - start]


def freq(midi: int) -> float:
    """Return the frequency of a MIDI note in Hz."""
    return 440.0 * 2.0 ** ((midi - 69) / 12.0)


def tone(midi: int, length: float, volume: float, harmonics: tuple[float, ...], decay: float) -> np.ndarray:
    """Make a decaying tone from harmonics, with a 2 ms attack and an 8 ms release."""
    t = np.arange(int(length * SAMPLE_RATE)) / SAMPLE_RATE
    wave_sum = sum(a * np.sin(2 * np.pi * freq(midi) * (i + 1) * t) for i, a in enumerate(harmonics))
    envelope = np.exp(-t * decay) * np.minimum(1.0, t / 0.002) * np.minimum(1.0, (length - t) / 0.008)
    return volume * wave_sum * envelope


def lead(midi: int, length: float) -> np.ndarray:
    """Return the player melody sound."""
    return tone(midi, length, 0.30, (1.0, 0.5, 0.33, 0.2), 2.5 if length > 0.5 else 6.0)


def music_box(midi: int, length: float) -> np.ndarray:
    """Return the melody sound of the waltz. It rings longer than the note, but a held note ends with the hold."""
    return tone(midi, length if length > 0.5 else 0.45, 0.34, (1.0, 0.12, 0.0, 0.28, 0.0, 0.08), 1.6 if length > 0.5 else 5.0)


def answer(midi: int, length: float) -> np.ndarray:
    """Return the rival melody sound. It is hollow, so that it is different from the lead."""
    return tone(midi, length, 0.24, (1.0, 0.0, 0.5, 0.0, 0.3), 7.0)


def kick() -> np.ndarray:
    """Return a kick drum."""
    t = np.arange(int(0.18 * SAMPLE_RATE)) / SAMPLE_RATE
    phase = 2 * np.pi * (45 * t + 90 / 35 * (1 - np.exp(-35 * t)))
    return 0.55 * np.sin(phase) * np.exp(-t * 18)


def noise(length: float, volume: float, decay: float, seed: int) -> np.ndarray:
    """Return a high-pass noise hit for the snare and the hi-hat."""
    samples = np.random.default_rng(seed).uniform(-1, 1, int(length * SAMPLE_RATE))
    t = np.arange(len(samples)) / SAMPLE_RATE
    return volume * np.diff(samples, prepend=0.0) * np.exp(-t * decay)


def backing(song: Song, first: int, last: int, drums: bool) -> None:
    """Add bass, chords, and drums to the measures from first to last - 1."""
    for measure in range(first, last):
        start = measure * MEASURE
        root, intervals = CHORDS[measure % 4]
        beat = song.seconds(start + PPQ) - song.seconds(start)
        for interval in intervals:
            song.add(start, tone(root + 12 + interval, beat * 3.8, 0.05, (1.0, 0.4, 0.2), 0.8))
        for i in range(4):
            tick = start + i * PPQ
            song.add(tick, tone(root - 12 if root > 44 else root, beat * 0.8, 0.22, (1.0, 0.5, 0.25), 4.0))
            if drums:
                song.add(tick, kick())
                song.add(tick + EIGHTH, noise(0.05, 0.08, 70, 1))
                if i % 2 == 1:
                    song.add(tick, noise(0.14, 0.20, 24, 2))


def count_in(song: Song) -> None:
    """Add eight clicks to the first two measures."""
    for i in range(8):
        song.add(i * PPQ, tone(93 if i % 4 == 0 else 88, 0.06, 0.30, (1.0,), 40.0))


def place(song: Song, tick: int, kind: str, degree: int, duration: int = 0,
          rival: bool = False, gold: bool = False, x: float | None = None, mirror: bool = False) -> None:
    """Add one chart note and its sound. A mirror changes the position, but not the sound."""
    note: dict = {"tick": tick, "type": kind}
    if kind == "top":
        zone = min(2, degree * 3 // len(song.scale))
        note["zone"] = 2 - zone if mirror else zone
    elif kind != "bigbang":
        x = x if x is not None else 0.14 + 0.12 * degree
        note["x"] = round(1.0 - x if mirror else x, 2)
    if duration:
        note["durationTicks"] = duration
    if rival:
        note["rival"] = True
    if gold:
        note["gold"] = True
    song.notes.append(note)

    length = song.seconds(tick + (duration or EIGHTH)) - song.seconds(tick)
    voice = answer if rival else music_box if song.beats == 3 else lead
    song.add(tick, voice(song.scale[degree] - (12 if rival else 0), length))
    if kind == "bigbang":
        for extra in (-24, -12, -5):
            song.add(tick, tone(song.scale[degree] + extra, 1.0, 0.16, (1.0, 0.5, 0.3), 3.0))
        song.add(tick, noise(0.6, 0.18, 6, 3))


def tutorial() -> Song:
    """Make the tutorial: one section for each note type, then a review.

    Each section has three measures with notes and one measure of rest.
    """
    song = Song("Tutorial - First Steps", "tutorial", "EASY", 1, [(0, 110.0)], 27)
    count_in(song)
    backing(song, 2, 26, drums=True)

    # (note type, [(measure, beat, scale degree, length in beats)])
    steps = [(0, 0, 1, 0), (0, 2, 3, 0), (1, 0, 5, 0), (1, 2, 3, 0),
             (2, 0, 1, 0), (2, 1, 2, 0), (2, 2, 4, 0), (2, 3, 5, 0)]
    zones = [(0, 0, 0, 0), (0, 2, 3, 0), (1, 0, 6, 0), (1, 2, 3, 0),
             (2, 0, 0, 0), (2, 1, 3, 0), (2, 2, 6, 0), (2, 3, 3, 0)]
    sections = [
        ("tap", steps),
        ("long", [(0, 0, 2, 2), (1, 0, 4, 2), (2, 0, 3, 3)]),
        ("vertical", [(m, b, 6 - d, n) for m, b, d, n in steps]),
        ("top", zones),
        ("bigbang", [(0, 0, 3, 0), (1, 0, 4, 0), (2, 0, 5, 0), (2, 2, 3, 0)]),
    ]
    for i, (kind, items) in enumerate(sections):
        start = (2 + 4 * i) * MEASURE
        for measure, beat, degree, length in items:
            place(song, start + measure * MEASURE + beat * PPQ, kind, degree, length * PPQ)

    review = [(0, 0, "tap", 2, 0), (0, 1, "tap", 4, 0), (0, 2, "long", 3, 2),
              (1, 1, "vertical", 1, 0), (1, 2, "top", 0, 0), (1, 3, "top", 6, 0),
              (2, 0, "tap", 5, 0), (2, 1, "vertical", 3, 0), (2, 2, "tap", 1, 0), (3, 0, "bigbang", 5, 0)]
    for measure, beat, kind, degree, length in review:
        # The last two taps are gold, so that the player sees a bounce before the first duel.
        place(song, 22 * MEASURE + measure * MEASURE + beat * PPQ, kind, degree, length * PPQ,
              gold=measure == 2 and kind == "tap")
    return song


# One line for each measure from measure 2: player notes, player pitches, rival
# notes, rival pitches. Each character is an eighth note. A pitch is an index of
# SCALE. Player: t tap, T gold tap, d two taps, v vertical, l long (two beats),
# o top, B bigbang. Rival: r tap, R gold tap, o top. "mirror" turns the player
# positions of that measure around, but not the melody.
DEMO_VERSE = """
t.t.t.tt 1.3.4.31 ........ ........
t.t.l... 2.3.4... ....r.r. ....4.3.
t.t.t.tt 1.3.4.31 ........ ........
"""
DEMO_BRIDGE = """
v.v.t.tt 5.4.3.43 ........ ........
o.o.l... 6.4.2... ....r.r. ....4.3.
v.v.t.tt 5.4.3.43 ........ ........
"""
DEMO_CHORUS = """
d.tttt.T 1.3454.3 ........ ........
t.T..... 2.4..... ....rrrr ....5432
d.tttt.T 1.3454.3 ........ ........
"""
DEMO_PATTERN = (
    # The verse is a question, and then the same phrase with a different end.
    DEMO_VERSE + "t.T..... 2.1..... ....r.rr ....3.21"
    + DEMO_VERSE + "T....... 3....... ....r.rr ....3.21"
    # The bridge repeats in a mirror.
    + DEMO_BRIDGE + "o.o.T... 6.4.1... ......rr ......21"
    + "\n" + "".join(f"{line} mirror\n" for line in DEMO_BRIDGE.split("\n") if line)
    + "B....... 5....... ..o.o.R. ..5.3.1."
    # The break, and a rise to the tempo change.
    + """
l....... 4....... ....o.o. ....5.3.
l....... 2....... ....o.o. ....5.3.
l...T... 3...5... ......rr ......32
t.t.t.T. 1.2.3.5. ........ ........
"""
    + DEMO_CHORUS + "o.o.T... 6.3.1... ......rr ......32"
    + DEMO_CHORUS + "o.o.T... 6.3.1... ......rR ......32"
    + """
B....... 1....... ........ ........
"""
)
DEMO_KINDS = {"t": "tap", "T": "tap", "v": "vertical", "l": "long", "o": "top", "B": "bigbang", "r": "tap", "R": "tap"}


def demo() -> Song:
    """Make the duel demo: call and response, with a tempo change to 144 BPM."""
    rows = [line.split() for line in DEMO_PATTERN.split("\n") if line]
    change = 2 + next(i for i, row in enumerate(rows) if row[0].startswith("d"))
    song = Song("Signal Drift", "signal-drift", "MEDIUM", 5, [(0, 128.0), (change * MEASURE, 144.0)],
                2 + len(rows), rival={"accuracy": 0.9, "rivalHp": 540, "playerHp": 650},
                music="../signal-drift-music/signal-drift.wav")
    count_in(song)
    backing(song, 2, 18, drums=True)
    backing(song, 18, 21, drums=False)
    backing(song, 21, song.measures - 1, drums=True)

    for i, (player, pitches, rival, rival_pitches, *options) in enumerate(rows):
        for kinds, degrees, is_rival in ((player, pitches, False), (rival, rival_pitches, True)):
            for slot, char in enumerate(kinds):
                if char == ".":
                    continue
                tick = (2 + i) * MEASURE + slot * EIGHTH
                degree = int(degrees[slot])
                if char == "d":
                    place(song, tick, "tap", degree, x=0.26)
                    place(song, tick, "tap", degree + 3, x=0.74)
                    continue
                place(song, tick, DEMO_KINDS[char], degree, 2 * PPQ if char == "l" else 0,
                      rival=is_rival, gold=char in "TR", mirror=bool(options) and not is_rival)
    return song


# The notes of the full chart that the easy chart keeps, one line for each measure
# from measure 2. It keeps beats 1 and 3, and more only at the end of a phrase, in
# the rise, and in the chorus. There are no notes between the beats.
EASY_VERSE = "x...x... x...x... x...x... x.x..... "
EASY_BRIDGE = "x...x... " * 4
EASY_BREAK = "x...x... x...x... x...x... x.x.x.x. "
EASY_CHORUS = "x.x.x... x.x..... x.x.x... x...x... "
EASY_MASK = EASY_VERSE * 2 + EASY_BRIDGE * 2 + EASY_BREAK + EASY_CHORUS * 2 + "x......."


def keep_notes(song: Song, mask: str) -> None:
    """Remove the player notes that a mask does not keep. The mask has one line for each measure from measure 2.

    An "x" keeps one note, and a "d" keeps two notes together.
    """
    kept = [note for note in song.notes if note.get("rival")]
    for i, line in enumerate(mask.split()):
        for slot, char in enumerate(line):
            tick = (2 + i) * song.beats * PPQ + slot * EIGHTH
            at_tick = [note for note in song.notes if note["tick"] == tick and not note.get("rival")]
            if char == "x" and at_tick:
                kept.append(at_tick[0])  # Two notes together become one.
            elif char == "d":
                kept.extend(at_tick)
    song.notes = kept


def easy_demo() -> Song:
    """Make the easy chart of the duel demo: the same music and rival, with fewer player notes."""
    song = demo()
    song.title, song.folder, song.difficulty, song.level = "Signal Drift (Easy)", "signal-drift-easy", "EASY", 3
    song.rival = {"accuracy": 0.9, "rivalHp": 300, "playerHp": 550}

    keep_notes(song, EASY_MASK)
    return song


# The notes that the hard chart adds, one line for each measure from measure 2.
# Each one is a vertical note on a beat, where the drums or the bass play. The melody
# stays in one hand, and the beat goes to the other hand. A digit is a position, as
# in SCALE. "mirror" turns the measure around, as in DEMO_PATTERN.
HARD_VERSE = "..1...5. ......1. ..1...5. "
HARD_BRIDGE = "..1...1. ......5. ..1...1. "
HARD_BREAK = "..1..... ..5..... ..5..... ..4...2. "
HARD_CHORUS = "..1...1. 5.1.3... ..1...1. ....4... "
HARD_BEAT = (HARD_VERSE + "..4..... " + HARD_VERSE + "5.1..... " + HARD_BRIDGE + "....4... "
             + HARD_BRIDGE + "........ " + HARD_BREAK + HARD_CHORUS * 2 + "........")
HARD_MIRROR = range(12, 16)


def add_beat(song: Song, beat: str, mirror: range = range(0)) -> None:
    """Add vertical notes for the other hand. The beat has one line for each measure from measure 2."""
    for i, line in enumerate(beat.split()):
        for slot, char in enumerate(line):
            if char == ".":
                continue
            x = 0.14 + 0.12 * int(char)
            # The music already has the sound, so this adds only the note.
            song.notes.append({"tick": (2 + i) * song.beats * PPQ + slot * EIGHTH, "type": "vertical",
                               "x": round(1.0 - x if i in mirror else x, 2)})


def hard_demo() -> Song:
    """Make the hard chart of the duel demo: all the notes of the full chart, and the beat for the other hand."""
    song = demo()
    song.title, song.folder, song.difficulty, song.level = "Signal Drift (Hard)", "signal-drift-hard", "HARD", 7
    song.rival = {"accuracy": 0.9, "rivalHp": 740, "playerHp": 650}

    add_beat(song, HARD_BEAT, HARD_MIRROR)
    return song


# The waltz has three beats in a measure, so each line has six eighth notes. The
# columns are: player notes, pitches (an index of WALTZ_SCALE), and the chord.
# The note characters are the same as in DEMO_PATTERN.
WALTZ_SCALE = [69, 71, 74, 76, 78, 81, 83]  # D major pentatonic, from A4
WALTZ_CHORDS = {"D": (38, (0, 4, 7)), "Bm": (35, (0, 3, 7)), "G": (43, (0, 4, 7)), "A": (45, (0, 4, 7)),
                "Em": (40, (0, 3, 7)), "F#m": (42, (0, 3, 7))}
WALTZ_VERSE = """
t.t.t. 2.3.4. D
l..... 4..... Bm
t.t.t. 6.5.4. G
l..... 3..... A
t.t.t. 2.3.4. D
t.ttt. 6.545. Bm
"""
# A circle on the first beat, and then two vertical notes: the step of a waltz.
WALTZ_BRIDGE = """
o.v.v. 6.3.1. Em
o.v.v. 5.3.0. A
o.v.v. 4.2.0. D
l..... 1..... Bm
o.v.v. 1.3.6. Em
o.v.v. 0.3.5. A
o.v.v. 1.2.6. G
T..... 3..... A
"""
WALTZ_CHORUS = """
d.t.t. 1.4.5. G
t.ttt. 5.432. A
t.t.t. 4.5.4. F#m
t.ttt. 4.321. Bm
d.t.t. 1.4.5. G
t.ttt. 5.656. A
"""
WALTZ_BREAK = """
l..... 5..... D
l..... 6..... G
l..... 3..... Em
t.t.t. 0.3.5. A
"""
WALTZ_PATTERN = (WALTZ_VERSE + "t...t. 2...1. G\nT..... 0..... A" + WALTZ_VERSE + "t.t.t. 1.2.3. G\nT..... 5..... A"
                 + WALTZ_BRIDGE + WALTZ_CHORUS + "l..... 4..... D\nT..... 5..... D" + WALTZ_BREAK
                 + WALTZ_CHORUS + "t.t.t. 4.3.2. D\nB..... 2..... D")


def waltz() -> Song:
    """Make the solo song: a slow waltz for one player, with a rest after each phrase."""
    rows = [line.split() for line in WALTZ_PATTERN.split("\n") if line]
    song = Song("Lantern Waltz", "lantern-waltz", "MEDIUM", 4, [(0, 132.0)], 2 + len(rows) + 1,
                music="../lantern-waltz-music/lantern-waltz.wav", scale=WALTZ_SCALE, beats=3)
    measure = 3 * PPQ
    for i in range(6):
        song.add(i * PPQ, tone(93 if i % 3 == 0 else 88, 0.06, 0.30, (1.0,), 40.0))

    beat = song.seconds(PPQ)
    for i, (kinds, degrees, chord) in enumerate(rows):
        start = (2 + i) * measure
        root, intervals = WALTZ_CHORDS[chord]
        is_break = 32 <= i < 36
        song.add(start, tone(root, beat * 2.6, 0.26, (1.0, 0.5, 0.25), 2.0))
        for offbeat in (1, 2):
            for interval in intervals:
                song.add(start + offbeat * PPQ, tone(root + 12 + interval, beat * 0.7, 0.06, (1.0, 0.4, 0.2), 4.0))
            if not is_break:
                song.add(start + offbeat * PPQ, noise(0.09, 0.09, 40, 1))
        if not is_break:
            song.add(start, 0.8 * kick())

        for slot, char in enumerate(kinds):
            tick = start + slot * EIGHTH
            if char == "d":
                place(song, tick, "tap", int(degrees[slot]), x=0.26)
                place(song, tick, "tap", int(degrees[slot]) + 3, x=0.74)
            elif char != ".":
                place(song, tick, DEMO_KINDS[char], int(degrees[slot]), 2 * PPQ if char == "l" else 0, gold=char == "T")
    return song


# The notes that the easy waltz keeps: at most beats 1 and 3, so that there is time
# between the notes. The bridge keeps the circle and the first vertical note, and the
# chorus has all three beats in two measures.
WALTZ_EASY_VERSE = "x...x. x..... " * 4
WALTZ_EASY_CHORUS = "x.x.x. x..... x...x. x..... x.x.x. x..... "
WALTZ_EASY_MASK = (WALTZ_EASY_VERSE * 2 + "x.x... x.x... x.x... x..... " * 2 + WALTZ_EASY_CHORUS + "x..... x..... "
                   + "x..... x..... x..... x...x. " + WALTZ_EASY_CHORUS + "x...x. x.....")


def easy_waltz() -> Song:
    """Make the easy chart of the waltz: the same music, with fewer notes."""
    song = waltz()
    song.title, song.folder, song.difficulty, song.level = "Lantern Waltz (Easy)", "lantern-waltz-easy", "EASY", 2
    keep_notes(song, WALTZ_EASY_MASK)
    return song


# The notes that the hard waltz adds, as in HARD_BEAT. The left hand plays the bass
# and the chords, as on a piano, and the right hand plays the melody. In the second half
# of the bridge, the hands change. The last measure of a phrase stays a rest.
WALTZ_HARD_VERSE = "0..... ..1.1. 1..... ..1.1. 0..... 1...1. "
WALTZ_HARD_BRIDGE = "1..... 1..... 1..... ..5.5. 5..... 4..... 4..... ...... "
WALTZ_HARD_CHORUS = "....1. 1..... 1...1. 1..... ....1. 1...1. "
WALTZ_HARD_BREAK = "..2.2. ..3.3. ..6.6. 4..... "
WALTZ_HARD_BEAT = (WALTZ_HARD_VERSE + "0..... ...... " + WALTZ_HARD_VERSE + "5..... ...... " + WALTZ_HARD_BRIDGE
                   + WALTZ_HARD_CHORUS + "..1.1. ...... " + WALTZ_HARD_BREAK + WALTZ_HARD_CHORUS + "0..... ......")


def hard_waltz() -> Song:
    """Make the hard chart of the waltz: all the notes of the full chart, and the accompaniment for the other hand."""
    song = waltz()
    song.title, song.folder, song.difficulty, song.level = "Lantern Waltz (Hard)", "lantern-waltz-hard", "HARD", 6
    add_beat(song, WALTZ_HARD_BEAT)
    return song


# Night Relay. One line for each measure from measure 2: player notes, rival notes, and
# rival positions (as in SCALE). The note characters are the same as in DEMO_PATTERN.
# The pitches come from night_relay_music.MELODY, so a player note without a melody note
# is an error. The rival plays only between the notes of the player, where the arpeggio
# of the music has a sound. There are no two player notes on adjacent eighth notes: at
# 170 BPM they are 176 ms apart, and the limit is 200 ms.
RELAY_INTRO = """
t..t..t. ........ ........
t...t... ......r. ......5.
t..t..T. ........ ........
........ r.r.r.r. 1.3.5.3.
"""
RELAY_VERSE = """
t.t.t.t. ........ ........
..t.T... ......rr ......42
t.t.t.t. ........ ........
..t.t... ......rr ......24
t.t.t.t. ........ ........
..t.T... ......rr ......42
v.v.v.v. ........ ........
l...T... ......r. ......3.
"""
RELAY_RISE = """
v.v.v.v. ........ ........
v.v.v.v. ........ ........
o.o.o.o. ........ ........
t.t.t.T. ........ ........
"""
# The first four measures are the same in the two choruses.
RELAY_CHORUS = """
d..t..t. ........ ........
t.t.t.t. .......r .......3
d..t..T. ........ ........
t.t.t.t. .......r .......1
"""
RELAY_CHORUS_END = """
d..t..T. ........ ........
t.t.t.t. .......r .......3
o.o.o.o. ........ ........
l...t.T. ..r..... ..5.....
"""
RELAY_BREAK = """
l....... ..o.o.r. ..2.6.3.
l....... ..o.o.r. ..2.6.3.
l...l... ..r...r. ..1...1.
l....... ..r.r.R. ..5.3.1.
"""
RELAY_FINAL_END = """
d..t..T. ........ ........
d.t.t.t. .......r .......3
o.o.o.o. ........ ........
v.v.v.T. ........ ........
B....... ........ ........
"""
RELAY_MIRROR = range(28, 32)  # The second rise has the positions of the first one in a mirror.


def melody_position(midi: int, rows: list[Row]) -> float:
    """Return the x position of a melody pitch: low sounds are on the left, and high sounds are on the right."""
    pitches = sorted({pitch for row in rows for pitch in row if pitch is not None})
    return 0.14 + 0.72 * pitches.index(midi) / (len(pitches) - 1)


def night_relay() -> Song:
    """Make the fast duel: the player has the melody, and the rival answers in its rests."""
    pattern = (RELAY_INTRO + RELAY_VERSE + RELAY_RISE + RELAY_CHORUS + RELAY_CHORUS_END + RELAY_BREAK + RELAY_RISE
               + RELAY_CHORUS + RELAY_FINAL_END)
    rows = [line.split() for line in pattern.split("\n") if line]
    song = Song("Night Relay", "night-relay", "MEDIUM", 5, [(0, night_relay_music.BPM)], 2 + len(rows),
                rival={"accuracy": 0.9, "rivalHp": 690, "playerHp": 620},
                music="../night-relay-music/night-relay.wav", samples=night_relay_music.render())
    # The last hit is not in the melody rows.
    melody: list[Row] = [*night_relay_music.MELODY, [88] + [None] * 7]
    for i, (player, rival, rival_positions) in enumerate(rows):
        for slot in range(8):
            tick = (2 + i) * MEASURE + slot * EIGHTH
            if player[slot] != ".":
                add_melody_note(song, tick, player[slot], melody, i, i in RELAY_MIRROR)
            if rival[slot] != ".":
                degree = int(rival_positions[slot])
                position = {"zone": degree * 3 // 7} if rival[slot] == "o" else {"x": round(0.14 + 0.12 * degree, 2)}
                gold = {"gold": True} if rival[slot] == "R" else {}
                song.notes.append({"tick": tick, "type": DEMO_KINDS[rival[slot]], **position, "rival": True, **gold})
    return song


def add_melody_note(song: Song, tick: int, char: str, rows: list[Row], index: int, mirror: bool = False) -> None:
    """Add one player note at a melody note. The music already has the sound, so this adds only the note.

    The rows are the melody of the full song, and the index is the row of this measure.
    """
    melody, slot = rows[index], tick % MEASURE // EIGHTH
    pitch = melody[slot]
    if pitch is None:
        raise ValueError(f"There is no melody note at tick {tick}.")
    x = melody_position(pitch, rows)
    x = round(1.0 - x if mirror else x, 2)
    if char == "d":  # Two taps: the melody, and an accent for the other hand.
        song.notes.append({"tick": tick, "type": "tap", "x": x})
        song.notes.append({"tick": tick, "type": "tap", "x": round(x + 0.4 if x < 0.5 else x - 0.4, 2)})
        return
    note: dict = {"tick": tick, "type": DEMO_KINDS[char]}
    if char == "o":
        # The pitches of one measure are near each other, so the range of the measure gives the circle.
        low, high = min(p for p in melody if p is not None), max(p for p in melody if p is not None)
        zone = min(2, (pitch - low) * 3 // (high - low))
        note["zone"] = 2 - zone if mirror else zone
    elif char != "B":
        note["x"] = x
    if char == "l":
        # The hold ends half a beat before the next note.
        note["durationTicks"] = (slots_to_next(melody, slot) - 1) * EIGHTH
    if char == "T":
        note["gold"] = True
    song.notes.append(note)


# The notes that the easy chart keeps, as in EASY_MASK. Most measures have beats 1 and 3. There is
# always one beat or more between two notes, which is 353 ms at this tempo.
RELAY_EASY_INTRO = "x....... x...x... x.....x. ........ "
RELAY_EASY_VERSE = "x...x... ....x... " * 3 + "x...x... x...x... "
RELAY_EASY_RISE = "x...x... x...x... x...x... x...x.x. "
RELAY_EASY_CHORUS = "x.....x. x...x... " * 3
RELAY_EASY_MASK = (RELAY_EASY_INTRO + RELAY_EASY_VERSE + RELAY_EASY_RISE + RELAY_EASY_CHORUS + "x...x... x.....x. "
                   + "x....... x....... x...x... x....... " + RELAY_EASY_RISE + RELAY_EASY_CHORUS
                   + "x...x... x...x.x. x.......")


def easy_night_relay() -> Song:
    """Make the easy chart of Night Relay: the same music and rival, with fewer player notes."""
    song = night_relay()
    song.title, song.folder, song.difficulty, song.level = "Night Relay (Easy)", "night-relay-easy", "EASY", 3
    song.rival = {"accuracy": 0.9, "rivalHp": 390, "playerHp": 580}
    keep_notes(song, RELAY_EASY_MASK)
    return song


# The notes that the hard chart adds, as in HARD_BEAT. The number of notes in each second makes
# a curve: the intro is easy, the first chorus is busy, the break is a rest with only a few
# notes for the free hand, and only the last four measures are the most difficult part.
RELAY_HARD_VERSE = "..5...5. 5....... ..1...1. 5....... ..5...5. 1....... 1...1... ..5..... "
RELAY_HARD_RISE = "..5...5. ..6...6. ..4...4. ..5.1... "
RELAY_HARD_CHORUS = "......1. ..5...5. ......5. ..5.5.6. ......1. ..1...1. ..4...2. ..1...1. "
RELAY_HARD_BREAK = "....1... ....1... ..5...1. ....1.1. "
RELAY_HARD_FINAL = "......1. ..5.5.5. ......5. ..5.5.6. ..1.1.1. ..1.1.1. ..5.5.2. 1.1.1... "
RELAY_HARD_BEAT = ("........ " * 4 + RELAY_HARD_VERSE + RELAY_HARD_RISE + RELAY_HARD_CHORUS + RELAY_HARD_BREAK
                   + RELAY_HARD_RISE + RELAY_HARD_FINAL + "........")


def hard_night_relay() -> Song:
    """Make the hard chart of Night Relay: all the notes of the medium chart, and the beat for the other hand."""
    song = night_relay()
    song.title, song.folder, song.difficulty, song.level = "Night Relay (Hard)", "night-relay-hard", "HARD", 8
    song.rival = {"accuracy": 0.9, "rivalHp": 960, "playerHp": 650}
    add_beat(song, RELAY_HARD_BEAT, RELAY_MIRROR)
    return song


# Morning Kites, a song that teaches hard charts. One line for each measure from measure 2: the
# melody notes, and the beat for the other hand (positions as in HARD_BEAT). The parts teach one
# thing at a time: the melody alone, a beat between the melody notes, both hands together, a rest
# with holds, and then a short peak. There is no rival, so that the player can look at the notes.
KITES_PATTERN = """
t...t.t. ........
t...t... ........
t...t.t. ........
t...T... ........
t...t.t. ..5.....
t.t.t... ......5.
t...t.t. ..5.....
l...t... ..1...5.
t...t.t. 5.5.....
t.t.T... 1.....1.
v.v.v.v. 4...2...
l...T... ..1...1.
d.t.t.t. ..5...1.
t.t.t... ..5...5.
t.ttt.t. 5.....5.
t.t.T... ..5...5.
d.t.t.t. ..5...1.
t.t.t... ..1...5.
t.ttt.t. 1.....5.
t.t.T... ..1...1.
l....... ....5...
l....... ....1.1.
l...l... ..5...1.
l....... ....2.2.
o.o.o.o. 4...2...
t.t.t.T. ..1...1.
d.t.t.t. ..5...1.
t.t.t... ..5.5.5.
t.ttt.t. 5...5.5.
t.t.T... ..5.5.5.
d.t.t.t. ..5.5.1.
d.t.t... ..1.1.1.
t.ttt.t. 1...1.1.
t.ttT... 2...2.2.
B....... ........
"""


def hard_morning_kites() -> Song:
    """Make the hard chart of Morning Kites: the melody in one hand, and the beat in the other hand."""
    rows = [line.split() for line in KITES_PATTERN.split("\n") if line]
    song = Song("Morning Kites (Hard)", "morning-kites-hard", "HARD", 6, [(0, morning_kites_music.BPM)], 2 + len(rows),
                music="../morning-kites-music/morning-kites.wav", samples=morning_kites_music.render())
    # The last hit is not in the melody rows.
    melody: list[Row] = [*morning_kites_music.MELODY, [77] + [None] * 7]
    for i, (player, _) in enumerate(rows):
        for slot, char in enumerate(player):
            if char != ".":
                add_melody_note(song, (2 + i) * MEASURE + slot * EIGHTH, char, melody, i)
    add_beat(song, " ".join(beat for _, beat in rows))
    return song


# The notes of the hard chart that the medium chart keeps. The melody stays, and the other hand
# plays only between the melody notes. Two notes together and short groups of eighth notes are
# only in the last chorus.
KITES_MEDIUM_MASK = """
x...x.x. x...x... x...x.x. x...x...
x...x.x. x.x.x... x.x.x.x. x...x...
x.x.x.x. x.x.x... x.x.x.x. x...x...
x.x.x.x. x.x.x.x. x.x.x.x. x.x.x...
x.x.x.x. x.x.x.x. x.x.x.x. x.x.x...
x....... x...x... x...x... x...x...
x.x.x.x. x.x.x.x.
d.x.x.x. x.x.x.x. x.xxx.x. x.x.x.x.
d.x.x.x. d.x.x.x. x.xxx.x. x.xxx.x.
x.......
"""


def morning_kites() -> Song:
    """Make the medium chart of Morning Kites: the hard chart with a much lighter beat."""
    song = hard_morning_kites()
    song.title, song.folder, song.difficulty, song.level = "Morning Kites", "morning-kites", "MEDIUM", 4
    keep_notes(song, KITES_MEDIUM_MASK)
    return song


# The notes of the medium chart that the easy chart keeps. Most measures have two notes, and the
# choruses have one more melody note in some measures.
KITES_EASY_MASK = """
x...x... x...x... x...x... x...x...
x...x... x...x... x...x... x...x...
x...x... x...x... x...x... x...x...
x...x.x. x...x... x...x.x. x...x...
x...x.x. x...x... x...x.x. x...x...
x....... x....... x...x... x.......
x...x... x...x...
x...x.x. x...x... x...x.x. x...x...
x...x.x. x...x... x...x.x. x...x.x.
x.......
"""


def easy_morning_kites() -> Song:
    """Make the easy chart of Morning Kites: the medium chart with fewer notes, and never two together."""
    song = morning_kites()
    song.title, song.folder, song.difficulty, song.level = "Morning Kites (Easy)", "morning-kites-easy", "EASY", 2
    keep_notes(song, KITES_EASY_MASK)
    return song


def write(song: Song) -> None:
    """Write the WAV file and the chart file of a song. Songs that share music write the same WAV file."""
    folder = CHARTS_ROOT / song.folder
    folder.mkdir(parents=True, exist_ok=True)
    if song.samples is not None:
        samples = song.samples
    else:
        samples = np.tanh(song.audio)
        samples = np.round(samples / np.max(np.abs(samples)) * 0.89 * 32767).astype("<i2")
    music = song.music or f"{song.folder}.wav"
    music_path = (folder / music).resolve()
    music_path.parent.mkdir(exist_ok=True)
    with wave.open(str(music_path), "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(samples.tobytes())

    notes = sorted(song.notes, key=lambda n: (n["tick"], n.get("rival", False), n.get("x", 0.0)))
    parts = [
        '  "version": 1',
        '  "meta": ' + json.dumps({"title": song.title, "artist": "Original", "charter": "simulator",
                                    "audioFile": music, "difficulty": song.difficulty,
                                    "level": song.level}),
        '  "timing": ' + json.dumps({"ppq": PPQ, "audioOffsetMs": 0,
                                      "bpmChanges": [{"tick": t, "bpm": b} for t, b in song.bpm_changes]}),
    ]
    if song.rival:
        parts.append('  "rival": ' + json.dumps(song.rival))
    parts.append('  "notes": [\n' + ",\n".join("    " + json.dumps(n) for n in notes) + "\n  ]")
    (folder / f"{song.folder}.rbchart.json").write_text("{\n" + ",\n".join(parts) + "\n}\n", encoding="utf-8")
    print(f"{song.folder}: {len(notes)} notes, {len(samples) / SAMPLE_RATE:.1f} s")


if __name__ == "__main__":
    write(tutorial())
    write(demo())
    write(easy_demo())
    write(hard_demo())
    write(waltz())
    write(easy_waltz())
    write(hard_waltz())
    write(night_relay())
    write(easy_night_relay())
    write(hard_night_relay())
    write(morning_kites())
    write(easy_morning_kites())
    write(hard_morning_kites())

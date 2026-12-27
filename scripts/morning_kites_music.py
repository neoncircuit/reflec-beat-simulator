"""Make the music of "Morning Kites", an original song in F major at 138 BPM.

The melody rows are here, and the chart uses the same rows, so each player note is on a
sound of the melody. The output is deterministic.
"""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

from song_sounds import (SAMPLE_RATE, Chord, Row, add_sound, clap, envelope, frequency_of, kick, noise, saw,
                         slots_to_next)

BPM = 138.0
BEAT = 60 / BPM
EIGHTH = BEAT / 2
COUNT_IN_MEASURES = 2

# The partials of a struck sound: the ratio to the pitch, and the volume.
PIANO = ((1, 1), (2.001, .55), (3.003, .32), (4.007, .2), (5.01, .1), (6.02, .06))
BELL = ((1, 1), (2, .25), (3, .35), (4.2, .12), (5.4, .08))

_ = None
F, C, DM, BB, GM, AM = (41, 4), (48, 4), (50, 3), (46, 4), (43, 3), (45, 3)
CHORUS_CHORDS: list[Chord] = [F, C, DM, BB, F, C, BB, C]
CHORUS: list[Row] = [
    [72, _, 69, _, 72, _, 77, _], [76, _, 74, _, 72, _, _, _], [74, _, 74, 72, 69, _, 72, _], [70, _, 72, _, 74, _, _, _],
    [72, _, 69, _, 72, _, 77, _], [79, _, 76, _, 72, _, _, _], [77, _, 77, 76, 74, _, 70, _], [72, _, 74, _, 76, _, _, _]]
VERSE: list[Row] = [
    [69, _, _, _, 72, _, 74, _], [74, _, 72, _, 70, _, _, _], [69, _, _, _, 72, _, 77, _], [76, _, _, _, 72, _, _, _],
    [69, _, _, _, 72, _, 74, _], [74, _, 77, _, 74, _, _, _], [70, _, 74, _, 79, _, 77, _], [76, _, _, _, 79, _, _, _]]
BREAK: list[Row] = [[74, _, _, _, _, _, _, _], [76, _, _, _, _, _, _, _], [72, _, _, _, 76, _, _, _], [77, _, _, _, _, _, _, _]]
BUILD: list[Row] = [[70, _, 74, _, 77, _, 74, _], [72, _, 76, _, 79, _, 76, _]]
FINAL: list[Row] = CHORUS[:4] + [
    [72, _, 69, _, 72, _, 77, _], [79, _, 76, _, 79, _, _, _], [77, _, 77, 76, 74, _, 77, _], [79, _, 76, 77, 79, _, _, _]]

# Values of Section.band.
QUIET, LIGHT, RISING, FULL = range(4)


@dataclass(frozen=True)
class Section:
    """One part of the song."""

    name: str
    chords: list[Chord]
    melody: list[Row]
    band: int
    lead: float


SECTIONS = [
    Section("intro", CHORUS_CHORDS[:4], CHORUS[:4], QUIET, .22), Section("verse", [DM, BB, F, C, DM, BB, GM, C], VERSE, LIGHT, .27),
    Section("chorus", CHORUS_CHORDS, CHORUS, FULL, .30), Section("break", [BB, C, AM, DM], BREAK, QUIET, .27),
    Section("build", [BB, C], BUILD, RISING, .27), Section("final", CHORUS_CHORDS, FINAL, FULL, .31),
]
# The melody of the full song. The first row is measure 2, after the count-in.
MELODY: list[Row] = [row for section in SECTIONS for row in section.melody]


def _struck(midi: float, length: float, partials: tuple[tuple[float, float], ...], decay: float) -> np.ndarray:
    """Return a struck sound, such as a piano or a bell. High partials end sooner."""
    t = np.arange(int(length * SAMPLE_RATE)) / SAMPLE_RATE
    frequency = frequency_of(midi)
    x = sum(a * np.sin(2 * np.pi * frequency * r * t) * np.exp(-t * decay * (1 + .5 * (r - 1)))
            for r, a in partials if frequency * r < 14000)
    return x * np.minimum(1, t / .002) * np.minimum(1, (length - t) / .012)


class _Mix:
    """The three buses of the song, and the gain that the bass drum pushes down."""

    def __init__(self, size: int) -> None:
        """Make silent buses of a size in samples."""
        self.music, self.lead, self.drums = np.zeros(size), np.zeros(size), np.zeros(size)
        self.duck = np.ones(size)

    def add_harmony(self, section: Section, index: int, start: float) -> None:
        """Add the piano, the bass, and the high bells of one measure."""
        (root, third), band = section.chords[index], section.band
        if band == QUIET:
            hits, length, decay = (0,), 3.8, 1.2
        elif band == LIGHT:
            hits, length, decay = (0, 4), 1.8, 2.2
        else:
            hits, length, decay = (0, 3, 6) if index % 2 == 0 else (0, 3, 6, 7), 1.4, 3
        for slot in hits:
            for interval in (0, third, 7, 12):
                pitch = root + 12 + interval
                add_sound(self.music, start + slot * EIGHTH, _struck(pitch - 12 if pitch > 67 else pitch, length * BEAT, PIANO, decay), .075)
        for slot in range(8):
            if band == QUIET or (band == LIGHT and slot % 2):
                continue
            x = saw(root - (0 if slot % 2 else 12), EIGHTH * (1.6 if band == LIGHT else .85), 3)
            add_sound(self.music, start + slot * EIGHTH, x * envelope(len(x), .003, 5), .11 if band == LIGHT else .13)
        if band in (RISING, FULL) or section.name == "break":
            high = 12 if section.name == "final" else 0
            for s in range(16):
                x = _struck(root + 36 + high * (s % 4 == 3) + [0, 7, third, 7][s % 4], .22, BELL, 12)
                add_sound(self.music, start + s * BEAT / 4, x, .022)

    def add_drums(self, section: Section, index: int, start: float) -> None:
        """Add the drums of one measure."""
        band = section.band
        if band == QUIET and not (section.name == "intro" and index >= 2):
            return
        for beat in range(4):
            time = start + beat * BEAT
            add_sound(self.drums, time, kick(), {QUIET: .2, LIGHT: .27, RISING: .28, FULL: .34}[band])
            first, count = round(time * SAMPLE_RATE), int(.2 * SAMPLE_RATE)
            self.duck[first:first + count] = .45 + .55 * np.linspace(0, 1, count)
            if band in (LIGHT, FULL):
                add_sound(self.drums, time + EIGHTH, noise(.10, 32, 9 + 2 * beat), .09 if band == FULL else .05)
            if band == FULL and beat % 2:
                add_sound(self.drums, time, clap(), .22)
        if band == RISING:
            for s in range(0, 16, 2 if index == 0 else 1):
                add_sound(self.drums, start + s * BEAT / 4, clap(), .05 + .05 * (index + s / 16))
        if band == FULL and index in (0, 4):
            add_sound(self.drums, start, noise(1.3, 3.4, 77), .10)

    def add_melody(self, section: Section, index: int, start: float) -> None:
        """Add the melody of one measure. The last chorus also has a second voice."""
        root, third = section.chords[index]
        row = section.melody[index]
        for slot, midi in enumerate(row):
            if midi is None:
                continue
            slots, time = slots_to_next(row, slot), start + slot * EIGHTH
            is_long = section.name == "break"
            x = _struck(midi + 12, max(.35, min(slots, 8 if is_long else 4) * EIGHTH * 1.15), BELL, 1.3 if is_long else 3.2)
            add_sound(self.lead, time, x, section.lead)
            add_sound(self.lead, time + 1.5 * EIGHTH, x, section.lead * .22)
            if section.band != QUIET or is_long:
                y = saw(midi, min(slots, 8 if is_long else 3) * EIGHTH * .95, 4, (-.08, .08))
                add_sound(self.lead, time, y * envelope(len(y), .006, .5 if is_long else 2.2), .16 if section.band == FULL else .11)
            if section.name == "final":
                below = next((b for b in (3, 4, 5, 7, 8, 9) if (midi - b - root) % 12 in (0, third, 7)), 12)
                y = _struck(midi + 12 - below, min(slots, 4) * EIGHTH, BELL, 3.2)
                add_sound(self.lead, time, y, section.lead * .4)

    def add_ending(self, time: float) -> None:
        """Add the last hit."""
        for interval in (0, 7, 12, 16, 19, 24):
            add_sound(self.music, time, _struck(53 + interval, 2.3, PIANO, 1.8), .08)
        add_sound(self.lead, time, _struck(89, 1.8, BELL, 2.2), .30)
        add_sound(self.drums, time, kick(), .4)
        add_sound(self.drums, time, noise(1.6, 2.8, 78), .10)


def render() -> np.ndarray:
    """Return the full song as 16-bit mono samples."""
    measures = COUNT_IN_MEASURES + len(MELODY)
    mix = _Mix(int((measures * 4 * BEAT + 2.6) * SAMPLE_RATE))
    for i in range(COUNT_IN_MEASURES * 4):
        count = int(.06 * SAMPLE_RATE)
        click = np.sin(2 * np.pi * frequency_of(93 if i % 4 == 0 else 88) * np.arange(count) / SAMPLE_RATE)
        add_sound(mix.drums, i * BEAT, click * envelope(count, .002, 40), .30)

    measure = COUNT_IN_MEASURES
    for section in SECTIONS:
        for index in range(len(section.melody)):
            start = measure * 4 * BEAT
            mix.add_harmony(section, index, start)
            mix.add_drums(section, index, start)
            mix.add_melody(section, index, start)
            measure += 1
    mix.add_ending(measure * 4 * BEAT)

    out = np.tanh((mix.music * mix.duck + mix.lead + mix.drums) * 1.1)
    out *= .80 / np.abs(out).max()  # About as loud as the other songs.
    return (out * 32767).astype("<i2")

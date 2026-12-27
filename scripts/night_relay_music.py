"""Make the music of "Night Relay", an original song in E minor at 170 BPM.

`generate-bundled-charts.py` uses this file. The melody rows are here, and the chart
uses the same rows, so each player note is on a sound of the melody. The output is
deterministic.
"""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

from song_sounds import (SAMPLE_RATE, Chord, Row, add_sound, clap, envelope, frequency_of, kick, noise, saw,
                         slots_to_next)

BPM = 170.0
BEAT = 60 / BPM
SIXTEENTH = BEAT / 4
COUNT_IN_MEASURES = 2

_ = None
MAIN_CHORDS: list[Chord] = [(40, 3), (36, 4), (43, 4), (38, 4), (40, 3), (36, 4), (45, 3), (47, 4)]
VERSE_CHORDS: list[Chord] = [(40, 3), (40, 3), (36, 4), (38, 4), (40, 3), (40, 3), (36, 4), (47, 4)]
RISE_CHORDS: list[Chord] = [(45, 3), (36, 4), (38, 4), (47, 4)]

INTRO: list[Row] = [[71, _, _, 76, _, _, 79, _], [78, _, 76, _, 74, _, 76, _], [74, _, _, 71, _, _, 74, _], [_] * 8]
VERSE: list[Row] = [
    [76, _, 76, _, 74, _, 71, _], [_, _, 74, _, 76, _, _, _], [76, _, 76, _, 79, _, 78, _], [_, _, 74, _, 69, _, _, _],
    [76, _, 76, _, 74, _, 71, _], [_, _, 74, _, 79, _, _, _], [79, _, 78, _, 76, _, 72, _], [75, _, _, _, 78, _, _, _]]
RISE: list[Row] = [
    [72, _, 72, _, 76, _, 72, _], [72, _, 76, _, 79, _, 76, _], [74, _, 74, _, 78, _, 74, _], [71, _, 75, _, 78, _, 83, _]]
CHORUS: list[Row] = [
    [71, _, _, 76, _, _, 79, _], [78, _, 76, _, 74, _, 76, _], [74, _, _, 71, _, _, 74, _], [69, _, 71, _, 74, _, 78, _],
    [79, _, _, 76, _, _, 83, _], [81, _, 79, _, 78, _, 79, _], [76, _, 76, 78, 79, _, 81, _], [78, _, _, _, 75, _, 78, _]]
BREAK: list[Row] = [[83, _, _, _, _, _, _, _], [79, _, _, _, _, _, _, _], [74, _, _, _, 79, _, _, _], [78, _, _, _, _, _, _, _]]
FINAL: list[Row] = CHORUS[:4] + [
    [83, _, _, 79, _, _, 88, _], [86, _, 83, _, 81, _, 79, _], [76, _, 78, _, 79, _, 81, _], [83, _, 81, _, 78, _, 75, _]]

# Values of Section.drums.
NO_DRUMS, KICK_AND_ROLL, LIGHT_DRUMS, FULL_DRUMS = range(4)


@dataclass(frozen=True)
class Section:
    """One part of the song, and how loud its layers are."""

    name: str
    chords: list[Chord]
    melody: list[Row]
    pad: float
    arpeggio: float
    bass: float
    drums: int
    lead: float


SECTIONS = [
    Section("intro", MAIN_CHORDS[:4], INTRO, .05, .07, 0, NO_DRUMS, .20),
    Section("verse", VERSE_CHORDS, VERSE, .035, .045, .09, LIGHT_DRUMS, .26),
    Section("rise", RISE_CHORDS, RISE, .05, .06, .06, KICK_AND_ROLL, .26),
    Section("chorus", MAIN_CHORDS, CHORUS, .05, .075, .10, FULL_DRUMS, .30),
    Section("break", MAIN_CHORDS[:4], BREAK, .065, .06, 0, NO_DRUMS, .28),
    Section("rise", RISE_CHORDS, RISE, .05, .065, .06, KICK_AND_ROLL, .27),
    Section("final", MAIN_CHORDS, FINAL, .055, .08, .10, FULL_DRUMS, .30),
]
# The melody of the full song. The first row is measure 2, after the count-in.
MELODY: list[Row] = [row for section in SECTIONS for row in section.melody]


def _lead_note(midi: int, length: float, brightness: float) -> np.ndarray:
    """Return one melody note: three saws, and one saw an octave lower."""
    x = saw(midi, length, brightness, (-.12, 0, .12)) + .5 * saw(midi - 12, length, 3)
    return x * envelope(len(x), .003, 1.1 if length > 1 else 2.5)


class _Mix:
    """The three buses of the song, and the gain that the bass drum pushes down."""

    def __init__(self, size: int) -> None:
        """Make silent buses of a size in samples."""
        self.music, self.lead, self.drums = np.zeros(size), np.zeros(size), np.zeros(size)
        self.duck = np.ones(size)

    def add_harmony(self, section: Section, index: int, start: float) -> None:
        """Add the chord, the arpeggio, and the bass of one measure."""
        root, third = section.chords[index]
        grow = index / len(section.melody)
        is_full, is_rise = section.drums == FULL_DRUMS, section.drums == KICK_AND_ROLL
        for interval in (0, third, 7, 12):
            x = saw(root + 12 + interval, 4 * BEAT * .98, 1.6 + 1.6 * is_full + 2 * grow * is_rise, (-.09, .09))
            add_sound(self.music, start, x * envelope(len(x), .02, .25), section.pad)
        steps = [0, 7, 12, 12 + third, 19, 12 + third, 12, 7]
        for s in range(16):
            if section.drums == LIGHT_DRUMS and s % 2:
                continue
            x = saw(root + 24 + steps[s % 8], SIXTEENTH * 1.6, 4 if is_full else 1.6 + 2.5 * grow)
            add_sound(self.music, start + s * SIXTEENTH, x * envelope(len(x), .002, 11), section.arpeggio)
            if section.bass and s % 4:
                x = saw(root - 12, SIXTEENTH * .95, 5)
                add_sound(self.music, start + s * SIXTEENTH, x * envelope(len(x), .003, 6), section.bass)

    def add_drums(self, section: Section, index: int, start: float) -> None:
        """Add the drums of one measure."""
        kit = section.drums
        is_last = index == len(section.melody) - 1
        for s in (0, 4, 8, 12):
            if kit == NO_DRUMS or (kit == KICK_AND_ROLL and is_last and s >= 8):
                continue
            add_sound(self.drums, start + s * SIXTEENTH, kick(), .36 if kit > KICK_AND_ROLL else .28)
            first, count = round((start + s * SIXTEENTH) * SAMPLE_RATE), int(.2 * SAMPLE_RATE)
            self.duck[first:first + count] = .35 + .65 * np.linspace(0, 1, count)
        if kit >= LIGHT_DRUMS:
            for s in (4, 12):
                add_sound(self.drums, start + s * SIXTEENTH, clap(), .24 if kit == FULL_DRUMS else .16)
            for s in range(2, 16, 4):
                add_sound(self.drums, start + s * SIXTEENTH, noise(.12, 28, 9 + s), .10 if kit == FULL_DRUMS else .06)
        if kit == FULL_DRUMS:
            for s in range(16):
                if s % 4 != 2:
                    add_sound(self.drums, start + s * SIXTEENTH, noise(.04, 80, 9 + s), .045)
        if kit == KICK_AND_ROLL:
            # The roll gets faster: quarter notes, eighth notes, and then sixteenth notes.
            for s in range(0, 16, [4, 4, 2, 1][index]):
                add_sound(self.drums, start + s * SIXTEENTH, clap(), .07 + .11 * (index + s / 16) / 4)
            if is_last:
                x = noise(4 * BEAT, 0, 21)
                add_sound(self.drums, start, x * np.linspace(0, 1, len(x)) ** 2, .09)

    def add_melody(self, section: Section, index: int, start: float) -> None:
        """Add the melody of one measure, with two echoes. The last chorus also has a second voice."""
        root, third = section.chords[index]
        row = section.melody[index]
        for slot, midi in enumerate(row):
            if midi is None:
                continue
            slots, time = slots_to_next(row, slot), start + slot * BEAT / 2
            length = (slots * .96 if section.name == "break" else min(slots, 3)) * BEAT / 2
            x = _lead_note(midi, length, 6 if section.drums == FULL_DRUMS else 3.5)
            for beats, gain in ((0, 1), (.75, .28), (1.5, .10)):
                add_sound(self.lead, time + beats * BEAT, x, section.lead * gain)
            if section.name == "final":
                below = 5 if (midi - 5 - root) % 12 in (0, third, 7) else 12
                add_sound(self.lead, time, _lead_note(midi - below, min(slots, 3) * BEAT / 2, 3), section.lead * .30)

    def add_ending(self, time: float) -> None:
        """Add the last hit."""
        for interval in (-12, 0, 7, 12, 15, 24):
            x = saw(52 + interval, 2.5, 4, (-.09, .09))
            add_sound(self.music, time, x * envelope(len(x), .003, 1.8, .4), .06)
        add_sound(self.lead, time, _lead_note(88, 1.4, 6), .24)
        add_sound(self.drums, time, kick(), .4)
        add_sound(self.drums, time, noise(2.2, 2.4, 78), .12)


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
            if section.drums == FULL_DRUMS and index == 0:
                add_sound(mix.drums, start, noise(1.4, 3.2, 77), .12)
            if section.drums == FULL_DRUMS and index == 4:
                add_sound(mix.drums, start, noise(1.2, 3.5, 79), .08)
            mix.add_harmony(section, index, start)
            mix.add_drums(section, index, start)
            mix.add_melody(section, index, start)
            measure += 1
    mix.add_ending(measure * 4 * BEAT)

    out = np.tanh((mix.music * mix.duck + mix.lead * (.55 + .45 * mix.duck) + mix.drums) * 1.15)
    out *= .72 / np.abs(out).max()  # About as loud as the other songs.
    return (out * 32767).astype("<i2")

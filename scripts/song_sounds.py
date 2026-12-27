"""Sounds and types that the scripts for the bundled songs share."""
from __future__ import annotations

import numpy as np

SAMPLE_RATE = 32000

# A chord is a root (MIDI note) and its third: 3 is minor, 4 is major. One chord for each measure.
Chord = tuple[int, int]
# One row for each measure, and one item for each eighth note. None is a rest.
Row = list[int | None]


def slots_to_next(row: Row, slot: int) -> int:
    """Return the number of eighth notes from a note to the next note, or to the end of the measure."""
    return next((k for k in range(1, 8 - slot) if row[slot + k] is not None), 8 - slot)


def frequency_of(midi: float) -> float:
    """Return the frequency of a MIDI note in Hz."""
    return 440.0 * 2 ** ((midi - 69) / 12)


def envelope(count: int, attack: float, decay: float, release: float = .012) -> np.ndarray:
    """Return an envelope with an attack, an exponential decay, and a short release."""
    t = np.arange(count) / SAMPLE_RATE
    return np.minimum(1, t / attack) * np.exp(-t * decay) * np.minimum(1, (count / SAMPLE_RATE - t) / release)


def saw(midi: float, length: float, brightness: float, detune: tuple[float, ...] = (0.0,)) -> np.ndarray:
    """Return saw waves without aliasing. A low brightness removes the high harmonics."""
    count = int(length * SAMPLE_RATE)
    t = np.arange(count) / SAMPLE_RATE
    out = np.zeros(count)
    for voice, offset in enumerate(detune):
        frequency = frequency_of(midi + offset)
        for k in range(1, int(min(40, 14000 / frequency)) + 1):
            out += 1 / k * np.exp(-(k - 1) / brightness) * np.sin(2 * np.pi * frequency * k * t + voice * 1.7 * k)
    return out / len(detune) ** 0.7


def kick() -> np.ndarray:
    """Return a bass drum."""
    t = np.arange(int(.22 * SAMPLE_RATE)) / SAMPLE_RATE
    phase = 2 * np.pi * (48 * t + 130 / 38 * (1 - np.exp(-38 * t)))
    return np.tanh(1.8 * np.sin(phase) * np.exp(-t * 13)) * np.minimum(1, (.22 - t) / .02)


def noise(length: float, decay: float, seed: int, smooth: int = 1) -> np.ndarray:
    """Return a noise hit. A larger smooth value makes it darker."""
    x = np.diff(np.random.default_rng(seed).uniform(-1, 1, int(length * SAMPLE_RATE)), prepend=0.0)
    if smooth > 1:
        x = np.convolve(x, np.ones(smooth) / smooth ** .5, "same")
    return x * np.exp(-np.arange(len(x)) / SAMPLE_RATE * decay)


def clap() -> np.ndarray:
    """Return a clap with a short tone in it."""
    x = noise(.18, 20, 5, 2)
    t = np.arange(len(x)) / SAMPLE_RATE
    return x * .8 + .5 * np.sin(2 * np.pi * 190 * t) * np.exp(-t * 35)


def add_sound(bus: np.ndarray, time: float, sound: np.ndarray, gain: float) -> None:
    """Mix a sound into a bus at a time in seconds."""
    start = round(time * SAMPLE_RATE)
    end = min(len(bus), start + len(sound))
    bus[start:end] += gain * sound[: end - start]

"""One easy tune in C major, on a radio two rooms away.

Sixteen bars of four at 3.5 seconds a bar: 56 seconds. The wood layer lasts half as long and goes
round twice. All layers start at the same moment, and the game thickens the music by fading them in.
"""

import numpy as np

from haltsound.registry import sound
from haltsound.synth import (
    RATE, band, body, boost, chance, clock, fade, hall, highpass, level, lowpass, noise, note, place_ring, points, samples,
    strike,
)

BEAT = 0.875
LENGTH = 64 * BEAT

# Two bars each.
CHORDS = [("C3", "G3", "E4"), ("F2", "A3", "C4"), ("C3", "G3", "E4"), ("G2", "B3", "D4"),
          ("A2", "C4", "E4"), ("F2", "A3", "C4"), ("G2", "B3", "F4"), ("C3", "G3", "E4")]

# Bar, beat, note, beats.
TUNE = [(0, 0, "E4", 1), (0, 1, "G4", 1), (0, 2, "C5", 2), (1, 0, "B4", 1), (1, 1, "A4", 1), (1, 2, "G4", 2),
        (2, 0, "A4", 1), (2, 1, "C5", 1), (2, 2, "A4", 2), (3, 0, "F4", 3), (4, 0, "E4", 1), (4, 1, "G4", 1), (4, 2, "E4", 2),
        (5, 0, "C4", 1), (5, 1, "D4", 1), (5, 2, "E4", 2), (6, 0, "D4", 1), (6, 1, "G4", 1), (6, 2, "B4", 2), (7, 0, "A4", 1), (7, 1, "G4", 2),
        (8, 0, "C5", 1), (8, 1, "B4", 1), (8, 2, "A4", 2), (9, 0, "E4", 3), (10, 0, "F4", 1), (10, 1, "A4", 1), (10, 2, "C5", 2),
        (11, 0, "A4", 3), (12, 0, "G4", 1), (12, 1, "F4", 1), (12, 2, "D4", 2), (13, 0, "F4", 1), (13, 1, "E4", 1), (13, 2, "D4", 2),
        (14, 0, "E4", 1), (14, 1, "D4", 1), (14, 2, "C4", 3)]


def radio(sound):
    """A small speaker behind a wall: no lows, no highs, a nasal middle and the room in between."""
    small = boost(highpass(lowpass(sound, 2400, ring=True), 170, ring=True), 850, 0.8, 5, ring=True)
    return hall(small, 0.8, 0.22, 1700, ring=True)


def _wave(hertz, colour):
    """One turn of a tone, from the loudness of its overtones."""
    turn = np.arange(2048) / 2048
    count = int(5000 / hertz)
    return sum(colour(k, hertz * k) * np.sin(2 * np.pi * k * turn + 0.7 * k * k) for k in range(1, count + 1))


def _play(wave, hertz):
    """Runs through the wave at a pitch that may change from sample to sample."""
    turn = np.cumsum(hertz) / RATE % 1 * len(wave)
    return np.interp(turn, np.arange(len(wave) + 1), np.append(wave, wave[0]))


def bowed(name, key, seconds):
    """Three players on one low string note, never quite together."""
    hertz, t = note(name), clock(seconds)
    wave = _wave(hertz, lambda k, h: 1 / k * (1 + 1.4 * np.exp(-((h - 430) / 170) ** 2) + 0.8 * np.exp(-((h - 1150) / 350) ** 2)))
    source, out = chance(key), np.zeros(len(t))
    for _ in range(3):
        a, b, c = source.random_sample(3)
        shake = 0.0018 * np.sin(2 * np.pi * (4.6 + 0.8 * a) * t + 6 * b) * points(seconds, (0, 0), (1.5, 1), (seconds, 1))
        out += _play(wave, hertz * (1 + 0.0022 * (c - 0.5) + shake))
    bow = band(noise(key + " bow", seconds), 500, 2200)
    swell = points(seconds, (0, 0), (0.7, 0.85), (seconds * 0.55, 1), (seconds - 1.4, 0.8), (seconds, 0))
    return (level(out) + 0.05 * level(bow)) * np.sin(swell * np.pi / 2) ** 2


def reed(name, key, seconds):
    """Two brass reeds a hair apart, with the breath of the bellows."""
    hertz, t = note(name), clock(seconds)
    wave = _wave(hertz, lambda k, h: (1.0 if k % 2 else 0.6) / k ** 0.75 * (1 + np.exp(-((h - 900) / 400) ** 2)))
    push = 1 - 0.006 * np.exp(-t / 0.09)    # A reed starts a little flat.
    out = level(_play(wave, hertz * push) + 0.7 * _play(wave, hertz * push * 1.0010))
    return fade(out + 0.02 * level(band(noise(key, seconds), 800, 3000)), start=0.09, end=0.22)


def plucked(name, key):
    """A bass string pulled with a finger."""
    hertz, long = note(name), 1.1
    modes = [(hertz * k, 1 / k ** 1.1, 0.42 / k ** 0.6) for k in range(1, 12)]
    return level(strike(modes, long, 1.8)) + 0.2 * level(band(noise(key, long), 300, 1500) * np.exp(-clock(long) / 0.01))


@sound("music.strings", loud=-37, loop=True, together=True, rate=16000,
       use="First layer: low strings. Start all three at the same moment and fade each in when it is needed.",
       looks="A plucked bass note on every second beat, over eight soft held chords.")
def strings():
    held, pulled = np.zeros(samples(LENGTH)), np.zeros(samples(LENGTH))
    for i, chord in enumerate(CHORDS):
        for voice, name in enumerate(chord):
            place_ring(held, i * 8 * BEAT - 0.3, (0.6, 0.8, 0.6)[voice] * bowed(name, f"bow {i} {voice}", 8 * BEAT + 0.8))
        for step in range(4):
            place_ring(pulled, (i * 8 + step * 2) * BEAT, (1.0, 0.75)[step % 2] * plucked(chord[step % 2], f"pull {i} {step}"))
    return radio(0.45 * level(held) + level(pulled))


@sound("music.harmonium", loud=-37, loop=True, together=True, rate=16000,
       use="Second layer: a harmonium with the tune.",
       looks="Single steps of a tune between 262 and 523 Hz with overtones, over a quiet pair of held notes.")
def harmonium():
    out = np.zeros(samples(LENGTH))
    for i, (bar, beat, name, beats) in enumerate(TUNE):
        place_ring(out, (bar * 4 + beat) * BEAT, reed(name, f"reed {i}", beats * BEAT + 0.1))
    for i, chord in enumerate(CHORDS):
        for name in chord[1:]:
            place_ring(out, i * 8 * BEAT, 0.16 * reed(name, f"hold {i} {name}", 8 * BEAT + 0.15))
    bellows = 1 + 0.10 * np.sin(2 * np.pi * 16 * clock(LENGTH) / LENGTH)
    return radio(out * bellows)


@sound("music.wood", loud=-40, loop=True, together=True, rate=16000,
       use="Third layer: wood blocks that walk like wheels over rail joints. Bring it in when the tension rises. Goes round twice in one turn of the others.",
       looks="Soft double knocks on every bar with lighter ticks between them. No held lines.")
def wood():
    half = LENGTH / 2
    low = body("low block", 310, 6, 0.75, (24, 0.02), tilt=1.0)
    high = body("high block", 720, 5, 0.8, (34, 0.02), tilt=1.0)
    out, source = np.zeros(samples(half)), chance("hands")

    def hit(beat, modes, loud):
        late = 0.012 * source.random_sample()
        place_ring(out, beat * BEAT + late, loud * (0.85 + 0.3 * source.random_sample()) * level(strike(modes, 0.3, 1.6)))

    for bar in range(8):
        hit(bar * 4, low, 1.0)
        hit(bar * 4 + 0.25, low, 0.7)
        hit(bar * 4 + 2, high, 0.45)
        if bar % 2:
            hit(bar * 4 + 3.5, high, 0.3)
        if bar % 4 == 3:
            hit(bar * 4 + 2.75, low, 0.4)
            hit(bar * 4 + 3, high, 0.35)
    return radio(out)

"""Tones, noise, filters and echoes.

Everything works on mono float arrays at 48 kHz. Filters and echoes are applied through the
Fourier transform. With `ring=True` they wrap around the end of the array, which is what makes
a loop without a seam: the tail of the last moment is already lying under the first.
"""

import zlib

import numpy as np

RATE = 48000


# Time and chance

def samples(seconds):
    return int(round(seconds * RATE))


def clock(seconds):
    """The time of every sample, in seconds."""
    return np.arange(samples(seconds)) / RATE


def chance(name):
    """A random source that depends only on its name. RandomState never changes its stream."""
    return np.random.RandomState(zlib.crc32(name.encode()))


def noise(name, seconds):
    return chance(name).random_sample(samples(seconds)) * 2 - 1


# Putting things together

def place(length, *parts):
    """Lays (start in seconds, sound) pairs into one array of `length` seconds."""
    out = np.zeros(samples(length))
    for start, sound in parts:
        at = samples(start)
        piece = sound[: max(0, len(out) - at)]
        out[at:at + len(piece)] += piece
    return out


def place_ring(out, start, sound):
    """Adds a sound to a loop. What runs past the end comes back in at the front."""
    at = samples(start) % len(out)
    while len(sound):
        piece = sound[: len(out) - at]
        out[at:at + len(piece)] += piece
        sound, at = sound[len(piece):], 0


def level(sound, peak=1.0):
    top = np.max(np.abs(sound))
    return sound * (peak / top) if top > 0 else sound


# Envelopes

def points(seconds, *pairs):
    """Straight lines between (time, value) pairs."""
    times, values = zip(*pairs)
    return np.interp(clock(seconds), times, values)


def fade(sound, start=0.0, end=0.0):
    """Smooth fades, in seconds."""
    out = sound.copy()
    for length, front in ((samples(start), True), (samples(end), False)):
        length = min(length, len(out))
        if length:
            ramp = 0.5 - 0.5 * np.cos(np.pi * np.arange(length) / length)
            if front:
                out[:length] *= ramp
            else:
                out[-length:] *= ramp[::-1]
    return out


def dying(seconds, time):
    """An exponential fade that falls to 37 percent in `time`."""
    return np.exp(-clock(seconds) / time)


# Filters (the usual second order audio filters, applied through their exact response)

def _apply(sound, response, ring, tail=0.25):
    size = len(sound) if ring else len(sound) + samples(tail)
    if not ring:
        size = 1 << int(np.ceil(np.log2(size)))
    turn = np.exp(-2j * np.pi * np.arange(size // 2 + 1) / size)
    return np.fft.irfft(np.fft.rfft(sound, size) * response(turn), size)[: len(sound)]


def _biquad(b, a):
    return lambda z: (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)


def _angles(hertz, q):
    w = 2 * np.pi * min(hertz, RATE * 0.49) / RATE
    return np.cos(w), np.sin(w) / (2 * q)


def lowpass_curve(hertz, q=0.707):
    c, a = _angles(hertz, q)
    return _biquad(((1 - c) / 2, 1 - c, (1 - c) / 2), (1 + a, -2 * c, 1 - a))


def highpass_curve(hertz, q=0.707):
    c, a = _angles(hertz, q)
    return _biquad(((1 + c) / 2, -(1 + c), (1 + c) / 2), (1 + a, -2 * c, 1 - a))


def bandpass_curve(hertz, q=1.0):
    c, a = _angles(hertz, q)
    return _biquad((a, 0.0, -a), (1 + a, -2 * c, 1 - a))


def bell_curve(hertz, q, decibels):
    c, a = _angles(hertz, q)
    g = 10 ** (decibels / 40)
    return _biquad((1 + a * g, -2 * c, 1 - a * g), (1 + a / g, -2 * c, 1 - a / g))


def shelf_curve(hertz, decibels):
    """Turns everything well above a pitch up or down by the same amount."""
    c, a = _angles(hertz, 0.707)
    g = 10 ** (decibels / 40)
    r = 2 * np.sqrt(g) * a
    return _biquad((g * (g + 1 + (g - 1) * c + r), -2 * g * (g - 1 + (g + 1) * c), g * (g + 1 + (g - 1) * c - r)),
                   (g + 1 - (g - 1) * c + r, 2 * (g - 1 - (g + 1) * c), g + 1 - (g - 1) * c - r))


def shelf(sound, hertz, decibels, ring=False):
    return _apply(sound, shelf_curve(hertz, decibels), ring)


def lowpass(sound, hertz, q=0.707, ring=False):
    return _apply(sound, lowpass_curve(hertz, q), ring)


def highpass(sound, hertz, q=0.707, ring=False):
    return _apply(sound, highpass_curve(hertz, q), ring)


def bandpass(sound, hertz, q=1.0, ring=False):
    return _apply(sound, bandpass_curve(hertz, q), ring)


def boost(sound, hertz, q, decibels, ring=False):
    return _apply(sound, bell_curve(hertz, q, decibels), ring)


def band(sound, low, high, ring=False):
    """Keeps what lies between two pitches."""
    return lowpass(highpass(sound, low, ring=ring), high, ring=ring)


def convolve(sound, other, ring=False):
    """Every sample of `sound` sets off a copy of `other`. The result is long enough for the tail."""
    if ring:
        size = length = len(sound)
        folded = np.zeros(size)
        place_ring(folded, 0, other)
        other = folded
    else:
        length = len(sound) + len(other) - 1
        size = 1 << int(np.ceil(np.log2(length)))
    return np.fft.irfft(np.fft.rfft(sound, size) * np.fft.rfft(other, size), size)[:length]


def warm(sound, drive):
    """Gentle overload, like an old amplifier or a hard hit on soft wood."""
    return np.tanh(sound * drive) / np.tanh(drive)


def cushion(sound, above=-10, ratio=3.0):
    """Holds back the short spike at the start of a hit, so that its body can be heard at a kind level.

    What rises more than `above` decibels (relative to the loudest moment) is pressed together. It
    follows the level over 3 ms, slow enough not to bend the wave itself.
    """
    window = np.hanning(samples(0.003) + 2)[1:-1]
    size = len(window)
    power = np.concatenate([np.zeros(size), sound ** 2, np.zeros(size)])
    now = np.sqrt(np.maximum(np.convolve(power, window / window.sum(), "same")[size:-size], 0)) + 1e-9
    limit = now.max() * 10 ** (above / 20)
    return sound * np.minimum(1.0, (now / limit) ** (1 / ratio - 1))


# Things that ring

def ring_out(modes, seconds):
    """Adds up fading tones. Each mode is (pitch in hertz, loudness, fade time in seconds)."""
    t = clock(seconds)
    out = np.zeros(len(t))
    for hertz, loud, time in modes:
        if hertz < RATE * 0.45:
            out += loud * np.exp(-t / time) * np.sin(2 * np.pi * hertz * t)
    return out


def body(name, lowest, count, spread, damping, tilt=1.0, wobble=0.12):
    """The tones of a solid thing with no clear pitch.

    `spread` is how far apart the tones lie, as a share of the lowest. `damping` is a pair: how fast
    everything fades, and how much faster the high tones go. `tilt` above 1 makes it duller.
    """
    source = chance("body " + name)
    slow, fast = damping
    modes = []
    for i in range(count):
        hertz = lowest * (1 + spread * i ** 1.15) * (1 + wobble * (source.random_sample() - 0.5))
        loud = (0.5 + source.random_sample()) / (1 + i) ** tilt
        modes.append((hertz, loud, 1 / (slow + fast * hertz)))
    return modes


def strike(modes, seconds, touch):
    """Hits something. `touch` is the contact time in milliseconds: long is soft, short is hard.

    The last third is damped, so that a long tone cut to length does not end in a click.
    """
    push = np.hanning(max(3, samples(touch / 1000)) + 2)[1:-1]
    return fade(convolve(ring_out(modes, seconds), push / push.sum())[: samples(seconds)], end=seconds / 3)


def specks(name, seconds, per_second, shape=None, skew=3.0):
    """Tiny clicks at random moments, most of them faint. The raw matter of rubbing and crackling.

    `shape` is an array that says how busy and how loud each moment is, from 0 to 1.
    """
    source = chance("specks " + name)
    count = samples(seconds)
    shape = np.ones(count) if shape is None else shape
    hit = source.random_sample(count) < shape * per_second / RATE
    loud = source.random_sample(count) ** skew
    sign = np.where(source.random_sample(count) < 0.5, -1.0, 1.0)
    return hit * loud * sign * shape


# Rooms

def booth(sound, wet=0.25, ring=False):
    """A small wooden room, close around the listener: a few early echoes and a very short tail."""
    source = chance("booth")
    size = samples(0.16)
    echo = np.zeros(size)
    for ms, loud in ((3.1, 0.5), (5.3, -0.42), (8.2, 0.36), (11.9, 0.3), (16.1, -0.24), (22.7, 0.18), (29.3, 0.13)):
        echo[samples(ms / 1000)] += loud
    tail = (source.random_sample(size) * 2 - 1) * np.exp(-np.arange(size) / RATE / 0.035) * 0.07
    tail[: samples(0.006)] = 0
    echo = lowpass(echo + tail, 3800)
    return _mix_room(sound, echo, wet, ring)


def hall(sound, seconds=1.4, wet=0.3, dull=2600, ring=False):
    """A platform with a roof, or a room far away."""
    size = samples(seconds)
    t = np.arange(size) / RATE
    tail = (chance("hall").random_sample(size) * 2 - 1) * np.exp(-t / (seconds / 5)) * np.minimum(1, t / 0.02)
    tail = lowpass(highpass(tail, 120), dull)
    return _mix_room(sound, tail / np.sqrt(np.sum(tail ** 2)), wet, ring)


def _mix_room(sound, echo, wet, ring):
    out = convolve(sound, echo, ring) * wet
    out[: len(sound)] += sound
    return out


# Pitch names

def note(name):
    """'D3' or 'Bb2' in hertz, with A4 at 440."""
    steps = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]]
    steps += {"b": -1, "#": 1}.get(name[1], 0)
    return 440.0 * 2 ** ((steps - 9) / 12 + int(name[-1]) - 4)

"""Numbers for sounds nobody has listened to yet."""

import numpy as np

from . import synth


MOST_BURST = -18   # The sharpest 10 ms any one sound may have in the mix.
MOST_PEAK = -9     # The highest any one sound may reach in the mix, in decibels of full scale.


def decibels(value):
    return 20 * np.log10(max(value, 1e-9))


def peak(sound):
    return decibels(np.max(np.abs(sound)))


def loudness(sound):
    """The loudest 400 ms, weighted for the ear as in ITU-R BS.1770 (LUFS, momentary).

    Shorter sounds are measured as if silence followed them, so a click counts as quieter than a
    tone of the same height, as it does for the ear.
    """
    padded = np.concatenate([np.zeros(synth.samples(0.4)), sound, np.zeros(synth.samples(0.4))])
    weighted = synth._apply(padded, _ear, ring=False)
    energy = np.concatenate([[0.0], np.cumsum(weighted ** 2)])
    window = synth.samples(0.4)
    return -0.691 + 10 * np.log10(max(np.max(energy[window:] - energy[:-window]) / window, 1e-12))


def burst(sound, window=0.01):
    """The loudest 10 ms, weighted for the ear. This is what makes a hit feel sharp."""
    size = synth.samples(window)
    weighted = synth._apply(np.concatenate([sound, np.zeros(size)]), _ear, ring=False)
    energy = np.concatenate([[0.0], np.cumsum(weighted ** 2)])
    return -0.691 + 10 * np.log10(max(np.max(energy[size:] - energy[:-size]) / size, 1e-12))


def _ear(z):
    # The two filters of BS.1770, with its published numbers for 48 kHz.
    shelf = synth._biquad((1.53512485958697, -2.69169618940638, 1.19839281085285), (1.0, -1.69065929318241, 0.73248077421585))
    cut = synth._biquad((1.0, -2.0, 1.0), (1.0, -1.99004745483398, 0.99007225036621))
    return shelf(z) * cut(z)


def start(sound, floor=-60):
    """When the sound first rises above `floor` decibels of full scale, in milliseconds."""
    loud = np.nonzero(np.abs(sound) > 10 ** (floor / 20))[0]
    return 1000.0 * loud[0] / synth.RATE if len(loud) else float("inf")


def on_phone(sound):
    """How much loudness is lost on a small speaker that plays little below 350 Hz, in decibels."""
    small = synth.highpass(synth.highpass(sound, 350), 350)
    return loudness(sound) - loudness(small)


def ending(sound, window=0.03):
    """How far the last moment before the final fade lies below the loudest moment, in decibels."""
    size, last = synth.samples(window), len(sound) - synth.samples(0.02)
    if last < 2 * size:
        return float("inf")
    energy = np.concatenate([[0.0], np.cumsum(sound ** 2)])
    power = energy[size:] - energy[:-size]
    return 10 * np.log10(np.max(power) / max(power[last - size], 1e-15))


def brightness(sound):
    """The middle of the spectrum in hertz: dull sounds are low, bright ones high."""
    power = np.abs(np.fft.rfft(sound)) ** 2
    return float(np.sum(power * np.fft.rfftfreq(len(sound), 1 / synth.RATE)) / np.sum(power))


def seam(sound):
    """How rough the joint of a loop is against the roughest ordinary moments inside it.

    Looks at the second difference, where a click stands out. At 1 or less the joint hides.
    """
    around = np.concatenate([sound[-3:], sound[:3]])
    inside = np.abs(np.diff(sound, 2))
    return float(np.max(np.abs(np.diff(around, 2))) / np.percentile(inside, 99.9))


def seam_step(sound, window=0.1):
    """How much the level jumps across the joint, next to the usual jump between neighbours, in decibels."""
    size = synth.samples(window)
    count = len(sound) // size
    levels = np.array([decibels(np.sqrt(np.mean(sound[i * size:(i + 1) * size] ** 2))) for i in range(count)])
    return float(abs(levels[0] - levels[-1])), float(np.percentile(np.abs(np.diff(levels)), 95))

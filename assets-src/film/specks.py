"""Things that are only a few texels big: dust in the lamp light, snow, breath on the glass."""

import numpy as np

from .registry import film


def _dab(frame, x, y, wide, light, cover):
    """Adds a soft dot. Later dots lie over earlier ones."""
    height, width = frame.shape[:2]
    low_x, low_y = int(np.floor(x)) - 1, int(np.floor(y)) - 1
    for row in range(max(0, low_y), min(height, low_y + 4)):
        for column in range(max(0, low_x), min(width, low_x + 4)):
            share = max(0, 1 - abs(column - x) / wide) * max(0, 1 - abs(row - y) / wide) * cover
            if share > 0:
                frame[row, column, :2] = light
                frame[row, column, 3] = 1 - (1 - frame[row, column, 3]) * (1 - share)


@film("lamp.dust", "In the light under the desk lamp. The anchor is the bulb", fps=8, texel_mm=2.5, anchor=(48, 95), loop=True, smooth=True)
def lamp_dust():
    count, size = 48, 96
    frames = np.zeros((count, size, size, 4))
    rolls = np.random.default_rng(3)
    for _ in range(46):
        x, y, depth = rolls.uniform(0, size), rolls.uniform(0, size), rolls.uniform(-1, 1)
        falls = rolls.integers(0, 2) * size
        sway = [(rolls.uniform(1, 5), rolls.integers(1, 4), rolls.uniform(0, 6.3)) for _ in range(4)]
        twinkle, late = rolls.integers(1, 4), rolls.uniform(0, 6.3)
        bright, wide = rolls.uniform(0.25, 0.8), rolls.uniform(0.7, 1.2)
        for i in range(count):
            turn = 2 * np.pi * i / count
            at_x = x + sum(far * np.sin(turn * times + start) for far, times, start in sway[:2])
            at_y = (y + falls * i / count + sum(far * np.sin(turn * times + start) for far, times, start in sway[2:])) % size
            # A cone of light that opens downward from the bulb. Dust outside it is dark and not seen.
            across = np.hypot(at_x - size / 2, depth * 20)
            inside = np.clip((at_y * 0.75 + 6 - across) / 10, 0, 1) * np.clip(at_y / 10, 0, 1) * np.clip((size - at_y) / 14, 0, 1)
            shine = 0.65 + 0.35 * np.sin(turn * twinkle + late)
            _dab(frames[i], at_x, at_y, wide, (1, 0.1), bright * inside * shine)
    return frames


def _snow(count, seed, big, cover):
    """One square of falling snow that repeats on all sides."""
    size = 96
    tile = np.zeros((1, size, size, 4))
    rolls = np.random.default_rng(seed)
    for _ in range(count):
        x, y, wide = rolls.integers(0, size), rolls.integers(0, size), rolls.integers(1, big + 1)
        for row in range(wide):
            for column in range(wide):
                tile[0, (y + row) % size, (x + column) % size] = (0.35, rolls.uniform(0.75, 1), 0, cover)
    return tile


_SNOW = "Outside the window, {}. Three sheets at different distances make the depth"


@film("snow.near", _SNOW.format("nearest"), fps=1, texel_mm=9, anchor=(48, 48), loop=True, scroll=(0.09, -0.5))
def snow_near():
    return _snow(15, 1, 2, 0.95)


@film("snow.middle", _SNOW.format("in the middle"), fps=1, texel_mm=12, anchor=(48, 48), loop=True, scroll=(0.06, -0.42))
def snow_middle():
    return _snow(34, 2, 2, 0.75)


@film("snow.far", _SNOW.format("far off"), fps=1, texel_mm=18, anchor=(48, 48), loop=True, scroll=(0.04, -0.36))
def snow_far():
    return _snow(70, 5, 1, 0.5)


@film("glass.breath", "On the inside of the pane, below the chin, so that no face is ever hidden", fps=10, texel_mm=5, anchor=(28, 20), smooth=True)
def glass_breath():
    count, height, width = 36, 40, 56
    rolls = np.random.default_rng(6)
    y, x = np.mgrid[0:height, 0:width]
    grain = rolls.random((height, width))
    for _ in range(2):
        grain = (grain + sum(np.roll(grain, step, axis) for axis in (0, 1) for step in (-1, 1))) / 5
    grain = (grain - grain.min()) / (grain.max() - grain.min())
    reach = 1 - np.hypot((x - 27.5) / 27, (y - 19.5) / 19)
    frames = np.zeros((count, height, width, 4))
    for i in range(count):
        seconds = i / 10
        # Comes at once, then dries from the edge inward.
        wet = min(1, seconds / 0.5) * np.clip(1 - (seconds - 0.7) / 2.8, 0, 1)
        thick = np.clip((reach - (1 - wet) * 0.95 - grain * 0.5) * 2.4, 0, 1)
        frames[i, :, :, 0], frames[i, :, :, 1], frames[i, :, :, 3] = 0.45, 0.9, thick * 0.45 * min(1, wet * 2)
    return frames

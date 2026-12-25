"""What flies when a bag is cut: small blocks that turn, fall and catch the light."""

import numpy as np

from .registry import film
from .smoke import TO_LAMP, TO_WINDOW


def _turned(axis, angle):
    x, y, z = axis
    cross = np.array(((0, -z, y), (z, 0, -x), (-y, x, 0)))
    return np.eye(3) + np.sin(angle) * cross + (1 - np.cos(angle)) * cross @ cross


def _draw(frame, depth, middle, half, turn, cover):
    """One block seen straight from the front: where each line of sight enters it, and how that side is lit."""
    height, width = depth.shape
    reach = np.linalg.norm(half) + 1
    low_x, high_x = max(0, int(middle[0] - reach)), min(width, int(middle[0] + reach) + 2)
    low_y, high_y = max(0, int(middle[1] - reach)), min(height, int(middle[1] + reach) + 2)
    if low_x >= high_x or low_y >= high_y:
        return
    x, y = np.meshgrid(np.arange(low_x, high_x) + 0.5, np.arange(low_y, high_y) + 0.5, indexing="ij")
    start = np.stack((x - middle[0], y - middle[1], np.zeros_like(x)), -1) @ turn
    way = np.array((0, 0, 1.0)) @ turn
    way = np.where(np.abs(way) < 1e-6, 1e-6, way)
    first, last = (-half - start) / way, (half - start) / way
    enter = np.minimum(first, last)
    side = enter.argmax(-1)
    near, far = enter.max(-1), np.maximum(first, last).min(-1)
    for i, j in zip(*np.nonzero(near < far)):
        column, row = low_x + i, height - 1 - (low_y + j)
        if near[i, j] + middle[2] < depth[row, column]:
            depth[row, column] = near[i, j] + middle[2]
            facing = np.zeros(3)
            facing[side[i, j]] = -np.sign(way[side[i, j]])
            facing = turn @ facing
            lit = [0.25 + 0.75 * max(0, facing @ towards / np.linalg.norm(towards)) for towards in (TO_LAMP, TO_WINDOW)]
            frame[row, column] = (*lit, 0, cover)


def _shower(count, frames, fps, texel_mm, size, sizes, speed, fall, drag, seed):
    """Blocks thrown out of a cut in the middle. sizes gives the range of each block's three lengths in texels.

    fall is in metres per second squared. Less than real gravity, so that the eye can follow.
    """
    rolls = np.random.default_rng(seed)
    result = np.zeros((frames, size, size, 4))
    depths = np.full((frames, size, size), np.inf)
    per_metre = 1000 / texel_mm
    for _ in range(count):
        half = np.array([rolls.uniform(*pair) for pair in sizes]) / 2
        axis = rolls.normal(size=3)
        axis /= np.linalg.norm(axis)
        start, spin = rolls.uniform(0, 6.3), rolls.uniform(-16, 16)
        place = np.array((size / 2 + rolls.uniform(-9, 9), size * 0.6 + rolls.uniform(-4, 4), 0.0))
        fast = np.array((rolls.normal(0, 0.55), rolls.uniform(0.0, 1.3), -rolls.uniform(0.1, 0.8))) * speed
        ends = rolls.uniform(0.6, 1)
        steps = 8
        for i in range(frames):
            cover = np.clip((ends * (frames - 1) - i) / 3, 0, 1)
            if cover > 0:
                _draw(result[i], depths[i], place, half, _turned(axis, start + spin * i / fps), cover)
            for _ in range(steps):
                fast = fast + (np.array((0, -fall, 0)) - drag * fast) / (fps * steps)
                place = place + fast * per_metre / (fps * steps)
    return result


@film("cut.splinters", "Out of a cut in wood, leather or card, in the colour of what was cut", fps=24, texel_mm=2.5, anchor=(48, 58))
def cut_splinters():
    return _shower(24, 16, 24, 2.5, 96, ((4, 11), (1.2, 2.4), (1.2, 2.4)), 0.85, 5.0, 1.5, 8)


@film("cut.lint", "Out of a cut in cloth or lining, in the colour of what was cut", fps=16, texel_mm=2.5, anchor=(48, 58))
def cut_lint():
    return _shower(30, 24, 16, 2.5, 96, ((1, 4), (1, 1.6), (1, 1.6)), 0.5, 0.7, 5.0, 5)

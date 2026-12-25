"""Steam and dust, blown about in smoke.py."""

import numpy as np

from .registry import film
from .smoke import Air, looped, picture


@film("kettle.steam", "Over the spout of a hot kettle", fps=12, texel_mm=5, anchor=(24, 1), loop=True, smooth=True)
def kettle_steam():
    warm_up, length, overlap = 60, 36, 12
    air = Air((48, 80, 32))
    x, y, z = air._cells
    frames = []
    for step in range(2 * (warm_up + length + overlap)):
        # The spout never blows quite evenly.
        at_x = 23.5 + 1.2 * np.sin(step * 0.21) + 0.8 * np.sin(step * 0.083 + 1)
        at_z = 15.5 + np.sin(step * 0.17 + 2)
        jet = np.exp(-((x - at_x) ** 2 + (y - 2) ** 2 + (z - at_z) ** 2) / 4) * (0.75 + 0.25 * np.sin(step * 0.33))
        air.dust, air.heat = np.maximum(air.dust, jet), np.maximum(air.heat, jet)
        air.step(lift=0.4, curl=0.15, fade=0.985, slow=0.997)
        if step % 2 and step >= 2 * warm_up:
            frames.append(air.dust.copy())
    # The top fades before it reaches the edge of the picture.
    fade = np.clip((79 - y) / 30, 0, 1)
    return np.stack([picture(dust * fade, 0.25) for dust in looped(frames, overlap)])


def _burst(size, foot, frames, speed, thick, seed):
    """Something flat comes down. The air under it is pressed out on all sides and takes the dust along."""
    air = Air(size)
    x, y, z = air._cells
    middle = (size[0] - 1) / 2, (size[2] - 1) / 2
    # How far outside the foot, and which way is out.
    out_x = np.sign(x - middle[0]) * np.maximum(np.abs(x - middle[0]) - foot[0] / 2, 0)
    out_z = np.sign(z - middle[1]) * np.maximum(np.abs(z - middle[1]) - foot[1] / 2, 0)
    away = np.hypot(out_x, out_z)
    rolls = np.random.default_rng(seed)
    # Dust lies in heaps of a few cells, never evenly.
    heaps = np.kron(rolls.random([n // 4 + 1 for n in size]), np.ones((4, 4, 4)))[: size[0], : size[1], : size[2]]
    air.dust = np.exp(-((away - 1.5) ** 2) / 4) * np.exp(-y / 1.5) * (away > 0) * np.clip(heaps * 2.4 - 0.7, 0.05, 1.6)
    pressed = np.exp(-y / 5) / (1 + away / 9) * (away > 0) * (0.55 + 0.9 * heaps)
    pushes = [pressed * out / np.maximum(away, 0.5) for out in (out_x, out_z)]
    # What lies behind the thing is hidden by it.
    hidden = (np.abs(x - middle[0]) < foot[0] / 2) & (z > middle[1] - foot[1] / 2)
    result = []
    for frame in range(frames):
        end = np.clip((frames - 1 - frame) / (frames * 0.7), 0, 1)
        result.append(picture(np.where(hidden, 0, air.dust), thick * end**1.5))
        for step in range(2):
            push = speed * 0.72 ** (2 * frame + step)
            air.wind[0] += push * pushes[0]
            air.wind[2] += push * pushes[1]
            air.wind[1] += 0.35 * push * pressed
            air.step(curl=0.35, fade=0.99, slow=0.93)
    return np.stack(result)


@film("bag.dust", "Where a bag lands. Stands at its front edge, scaled to its width (this one is 48 cm wide)", fps=15, texel_mm=5, anchor=(76, 0))
def bag_dust():
    return _burst((152, 36, 64), (96, 32), 18, 2.4, 0.4, 4)


@film("stamp.dust", "Where a stamp hits. Stands at the front edge of the stamp", fps=15, texel_mm=5, anchor=(32, 0))
def stamp_dust():
    return _burst((64, 28, 48), (20, 20), 14, 1.8, 0.35, 11)

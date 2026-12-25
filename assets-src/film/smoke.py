"""Smoke, steam and dust: a small wind tunnel in three dimensions, and the light in it.

Arrays run X (right), Y (up), Z (away). Lengths are in cells and time is in frames.
"""

import numpy as np

# Where the light comes from, seen from a puff: the lamp from the upper right in front, the window from behind on the left.
TO_LAMP = np.array((0.55, 0.75, -0.37))
TO_WINDOW = np.array((-0.45, 0.35, 0.82))


def look_up(values, at):
    """The values at places between the cells. Outside the box the edge goes on."""
    first, part, last = [], [], np.array(values.shape) - 1
    for axis in range(3):
        spot = np.clip(at[axis], 0, last[axis])
        whole = np.minimum(spot.astype(np.int32), last[axis] - 1)
        first.append(whole)
        part.append(spot - whole)
    flat, (_, high, deep) = values.ravel(), values.shape
    corner = (first[0] * high + first[1]) * deep + first[2]
    x, y, z = part
    near = (flat[corner] * (1 - x) + flat[corner + high * deep] * x) * (1 - y) + (flat[corner + deep] * (1 - x) + flat[corner + high * deep + deep] * x) * y
    corner += 1
    far = (flat[corner] * (1 - x) + flat[corner + high * deep] * x) * (1 - y) + (flat[corner + deep] * (1 - x) + flat[corner + high * deep + deep] * x) * y
    return near * (1 - z) + far * z


class Air:
    """Moving air with something in it. floor closes the lower side."""

    def __init__(self, size, floor=True):
        self.size, self.floor = size, floor
        self.wind = [np.zeros(size) for _ in range(3)]
        self.dust = np.zeros(size)
        self.heat = np.zeros(size)
        self._cells = np.meshgrid(*(np.arange(n, dtype=np.float64) for n in size), indexing="ij")
        # The pressure is found on a box twice as high with its mirror image below, which is what a floor does.
        self._high = size[1] * 2 if floor else size[1]
        waves = [2 * np.pi * np.fft.fftfreq(n) for n in (size[0], self._high)] + [2 * np.pi * np.fft.rfftfreq(size[2])]
        self._waves = np.meshgrid(*waves, indexing="ij")
        self._square = sum(w * w for w in self._waves)
        self._square[0, 0, 0] = 1

    def step(self, lift=0.0, curl=0.0, fade=1.0, slow=1.0):
        """One step on: whirls are kept alive, warm air rises, everything moves with the wind."""
        if curl:
            self._keep_whirls(curl)
        self.wind[1] += lift * self.heat
        self._make_even()
        back = [self._cells[axis] - self.wind[axis] for axis in range(3)]
        self.wind = [look_up(w, back) * slow for w in self.wind]
        self.dust = look_up(self.dust, back) * fade
        self.heat = look_up(self.heat, back) * fade
        # Nothing comes back in from the sides.
        for values in (self.dust, self.heat):
            values[[0, -1]] = 0
            values[:, -1] = 0
            values[:, :, [0, -1]] = 0

    def _make_even(self):
        """Air cannot pile up. Takes away the part of the wind that would."""
        full = self.wind
        if self.floor:
            full = [np.concatenate((w[:, ::-1] * sign, w), 1) for w, sign in zip(self.wind, (1, -1, 1))]
        waves = [np.fft.rfftn(w) for w in full]
        piled = sum(k * w for k, w in zip(self._waves, waves)) / self._square
        full = [np.fft.irfftn(w - k * piled, s=(self.size[0], self._high, self.size[2])) for k, w in zip(self._waves, waves)]
        self.wind = [w[:, -self.size[1] :] for w in full]

    def _keep_whirls(self, strength):
        """A coarse grid eats small whirls. This gives them back a push (vorticity confinement)."""
        u, v, w = self.wind
        spin = np.stack((
            np.gradient(w, axis=1) - np.gradient(v, axis=2),
            np.gradient(u, axis=2) - np.gradient(w, axis=0),
            np.gradient(v, axis=0) - np.gradient(u, axis=1),
        ))
        inward = np.stack(np.gradient(np.sqrt((spin**2).sum(0))))
        inward /= np.sqrt((inward**2).sum(0)) + 1e-5
        push = np.cross(inward, spin, axis=0)
        for axis in range(3):
            self.wind[axis] += strength * push[axis]


def looped(frames, overlap):
    """Closes a film into a loop: its last frames fade into the ones just before its start."""
    frames = np.asarray(frames)
    length = len(frames) - overlap
    share = ((np.arange(overlap) + 1) / (overlap + 1)).reshape(-1, *[1] * (frames.ndim - 1))
    result = frames[overlap:].copy()
    result[length - overlap :] = frames[length:] * (1 - share) + frames[:overlap] * share
    return result


def picture(dust, thick, self_shadow=0.35, reach=14):
    """The puff from the front as height x width x 4, top row first: lamp light, window light, unused, cover."""
    cells = np.meshgrid(*(np.arange(n, dtype=np.float64) for n in dust.shape), indexing="ij")
    lit = []
    for towards in (TO_LAMP, TO_WINDOW):
        way = towards / np.linalg.norm(towards)
        between = sum(look_up(dust, [cells[a] + way[a] * s for a in range(3)]) for s in np.arange(1.5, reach, 2)) * 2
        # Light that gets lost on the way comes back from all sides, so nothing turns black.
        lit.append(0.22 + 0.78 * np.exp(-between * thick * self_shadow))
    cover = 1 - np.exp(-dust * thick)
    left = np.cumprod(np.concatenate((np.ones_like(cover[:, :, :1]), 1 - cover), 2), 2)
    seen = left[:, :, :-1] * cover
    total = seen.sum(2)
    result = np.zeros((dust.shape[1], dust.shape[0], 4))
    for channel, light in enumerate(lit):
        result[:, :, channel] = ((seen * light).sum(2) / np.maximum(total, 1e-6)).T[::-1]
    result[:, :, 3] = total.T[::-1]
    return result

"""The Quiet, seen from above. Works on a finished render: fog is added up along each line of sight.

The fog is a grid of flat layers. What it adds and hides is worked out once per layer at a quarter of the
picture's size, where it is smooth, and then read at the exact height of what each pixel sees.
"""

import numpy as np


class Fog:
    def __init__(self, reach, step, density, colour):
        """density is [layer, x, y] per metre, colour is [layer, x, y, 3]. The grid covers -reach to reach."""
        self.reach, self.step, self.density, self.colour = reach, step, density, colour

    def _read(self, grid, x, y):
        """Between the four nearest cells. Outside the grid its edge goes on for ever."""
        cells = grid.shape[0]
        column = np.clip((x + self.reach) / (2 * self.reach) * cells - 0.5, 0, cells - 1.001)
        row = np.clip((y + self.reach) / (2 * self.reach) * cells - 0.5, 0, cells - 1.001)
        a, b = column.astype(np.int32), row.astype(np.int32)
        u, v = column - a, row - b
        if grid.ndim == 3:
            u, v = u[..., None], v[..., None]
        return (grid[a, b] * (1 - u) + grid[a + 1, b] * u) * (1 - v) + (grid[a, b + 1] * (1 - u) + grid[a + 1, b + 1] * u) * v

    def _layers(self, eye, rays):
        """For every layer from the top down: the light picked up and the share let through so far."""
        count = len(self.density)
        added = np.zeros((count + 1, *rays.shape[:2], 3), np.float32)
        through = np.ones((count + 1, *rays.shape[:2]), np.float32)
        slant = self.step * np.linalg.norm(rays, axis=2) / -rays[:, :, 2]
        for layer in range(count - 1, -1, -1):
            far = ((layer + 0.5) * self.step - eye[2]) / rays[:, :, 2]
            x, y = eye[0] + far * rays[:, :, 0], eye[1] + far * rays[:, :, 1]
            passed = np.exp(-self._read(self.density[layer], x, y) * slant)
            glow = self._read(self.colour[layer], x, y)
            added[layer] = added[layer + 1] + (through[layer + 1] * (1 - passed))[:, :, None] * glow
            through[layer] = through[layer + 1] * passed
        return added, through

    def over(self, light, heights, eye, corners):
        """Adds the fog to a picture in linear light, bottom row first.

        heights is what each spot of the picture shows, in metres, with twice the rows and columns.
        corners are the view directions at the bottom left, bottom right and top left of the picture.
        """
        high, wide = light.shape[:2]
        rows, columns = high // 4 + 2, wide // 4 + 2
        low_left, low_right, top_left = corners

        def direction(across, up):
            return low_left + across[..., None] * (low_right - low_left) + up[..., None] * (top_left - low_left)

        across, up = np.meshgrid(np.linspace(0, 1, columns), np.linspace(0, 1, rows))
        added, through = self._layers(eye, direction(across, up).astype(np.float32))
        layers = len(self.density)
        result = np.empty_like(light)
        for start in range(0, high, 64):
            stop = min(high, start + 64)
            at = heights[2 * start : 2 * stop]
            up, across = np.mgrid[2 * start : 2 * stop, 0 : 2 * wide].astype(np.float32)
            row = (up + 0.5) / (2 * high) * (rows - 1)
            column = (across + 0.5) / (2 * wide) * (columns - 1)
            level = np.clip(at / self.step, 0, layers - 0.001)
            a, b, c = row.astype(np.int32), column.astype(np.int32), level.astype(np.int32)
            u, v, w = row - a, column - b, level - c
            glow, clear = 0, 0
            for da, db, dc in np.ndindex(2, 2, 2):
                share = (u if da else 1 - u) * (v if db else 1 - v) * (w if dc else 1 - w)
                glow = glow + added[c + dc, a + da, b + db] * share[:, :, None]
                clear = clear + through[c + dc, a + da, b + db] * share
            shape = (stop - start, 2, wide, 2)
            glow = glow.reshape(*shape, 3).mean((1, 3))
            clear = clear.reshape(shape).mean((1, 3))
            result[start:stop] = light[start:stop] * clear[:, :, None] + glow
        return result

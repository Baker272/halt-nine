"""A round-topped loaf with three cuts across the crust."""

from haltvox.shapes import inside_ellipse
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

LENGTH, HEIGHT, DEPTH = 38, 20, 18


def _inside(x, y, z):
    # A dome above a flat base, rounded at both ends.
    if not (0 <= x < LENGTH and 0 <= y < HEIGHT and 0 <= z < DEPTH):
        return False
    dx, dz = 2 * x + 1 - LENGTH, 2 * z + 1 - DEPTH
    up = max(0, 2 * y + 1 - 6)
    return dx ** 4 * DEPTH ** 2 * (2 * HEIGHT - 6) ** 2 + (dz * dz * (2 * HEIGHT - 6) ** 2 + up * up * DEPTH ** 2) * LENGTH ** 4 <= (
        LENGTH ** 4 * DEPTH ** 2 * (2 * HEIGHT - 6) ** 2
    ) and (y > 1 or inside_ellipse(x, z, LENGTH - 2, DEPTH - 1))


def build():
    loaf = Volume(LENGTH, HEIGHT, DEPTH)
    for x in range(LENGTH):
        for y in range(HEIGHT):
            for z in range(DEPTH):
                if not _inside(x, y, z):
                    continue
                skin = not all(
                    _inside(x + dx, y + dy, z + dz)
                    for dx, dy, dz in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
                )
                loaf.set(x, y, z, "bread_crust" if skin else "bread_crumb")
    # Slanting cuts that open onto the pale crumb.
    for start in (7, 16, 25):
        for z in range(2, DEPTH - 2):
            for wide in range(3):
                x = start + z // 3 + wide
                top = max((y for y in range(HEIGHT) if loaf.get(x, y, z)), default=None)
                if top is not None and top > 8:
                    loaf.set(x, top, z, None)
                    loaf.set(x, top - 1, z, "bread_crumb")
    return loaf.trimmed()

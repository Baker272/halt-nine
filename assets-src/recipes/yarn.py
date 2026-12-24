"""Two balls of yarn run through with knitting needles."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def _ball(volume, cx, cy, cz, radius, material, stripe):
    for x in range(cx - radius, cx + radius):
        for y in range(cy - radius, cy + radius):
            for z in range(cz - radius, cz + radius):
                dx, dy, dz = 2 * (x - cx) + 1, 2 * (y - cy) + 1, 2 * (z - cz) + 1
                if dx * dx + dy * dy + dz * dz <= 4 * radius * radius:
                    volume.set(x, y, z, stripe if (x + y) % 6 == 0 else material)


def build():
    yarn = Volume(34, 30, 16)
    _ball(yarn, 10, 8, 8, 8, "cotton_ochre", "bread_crumb")
    _ball(yarn, 23, 7, 8, 7, "wool_rose", "velvet_plum")
    for step in range(22):
        yarn.box((5 + step, 6 + step, 7), (6 + step, 8 + step, 8), "wood")
        yarn.box((28 - step, 6 + step, 9), (29 - step, 8 + step, 10), "wood")
    for x in (25, 5):
        yarn.box((x, 27, 7), (x + 4, 30, 10), "brass")
    return yarn.trimmed()

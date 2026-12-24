"""A squat enamel kettle, empty, with a spout and a wooden grip."""

from haltvox.shapes import inside_ellipse
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS, BODY = 20, 17


def build():
    kettle = Volume(32, 30, ACROSS)
    for y in range(BODY):
        inset = 3 if y >= BODY - 2 else 1 if y >= BODY - 5 or y < 1 else 0
        wide = ACROSS - 2 * inset
        for z in range(wide):
            for x in range(wide):
                if not inside_ellipse(x, z, wide, wide):
                    continue
                skin = y in (0, BODY - 1) or not all(
                    0 <= x + dx < wide and 0 <= z + dz < wide and inside_ellipse(x + dx, z + dz, wide, wide)
                    for dx, dz in ((2, 0), (-2, 0), (0, 2), (0, -2))
                )
                if skin:
                    kettle.set(6 + inset + x, y, inset + z, "enamel_signal_red")
    for step in range(9):
        kettle.box((step, 15 - step, 8), (step + 4, 17 - step, 12), "enamel_signal_red")
    kettle.box((13, BODY, 7), (19, BODY + 2, 13), "tin")
    kettle.box((15, BODY + 2, 9), (17, BODY + 4, 11), "wood")
    for x in (7, 23):
        kettle.box((x, BODY - 4, 9), (x + 2, 27, 11), "steel")
    kettle.box((7, 26, 8), (25, 29, 12), "wood")
    return kettle.trimmed()

"""The Board's lever in its slotted base."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    lever = Volume(28, 64, 40)
    lever.box((0, 0, 0), (28, 12, 40), "steel")
    lever.box((2, 12, 4), (26, 14, 36), "brass")
    lever.box((12, 10, 6), (16, 14, 34), None)
    for step in range(38):
        z = 22 - step // 3
        lever.box((12, 10 + step, z), (16, 11 + step, z + 4), "tin")
    for y, wide in enumerate((6, 10, 12, 12, 12, 12, 10, 6)):
        cylinder(lever, 14 - wide // 2, 11 - wide // 2, wide, 48 + y * 2, 50 + y * 2, "enamel_signal_red")
    return lever.trimmed()

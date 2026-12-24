"""The alarm bell that rings when the shutter drops. It swings from its bracket."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: JOINT in the parent's voxels meets PIVOT in its own.
PARENT, JOINT, PIVOT = "booth_bell_bracket", (6, 0, 2), (10, 24, 10)


def build():
    bell = Volume(20, 24, 20)
    for y, wide in enumerate((20, 18, 16, 14, 14, 14, 12, 12, 10, 8)):
        cylinder(bell, 10 - wide // 2, 10 - wide // 2, wide, 4 + y * 2, 6 + y * 2, "brass")
    for y, wide in enumerate((16, 14, 12, 10, 10)):
        cylinder(bell, 10 - wide // 2, 10 - wide // 2, wide, 4 + y * 2, 6 + y * 2, None)
    bell.box((9, 6, 9), (11, 14, 11), "steel")
    cylinder(bell, 7, 7, 6, 0, 6, "steel")
    return bell.trimmed()

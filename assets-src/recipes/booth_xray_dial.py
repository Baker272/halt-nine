"""A dial of the X-ray cabinet, turned to scrub the plate."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: JOINT in the parent's voxels meets PIVOT in its own.
PARENT, JOINT, PIVOT = "booth_xray_cabinet", (124, 78, 2), (8, 8, 4)


def build():
    dial = Volume(16, 16, 4)
    disc(dial, 0, 0, 16, 1, 4, "brass")
    disc(dial, 3, 3, 10, 0, 2, "stone_dark")
    dial.box((7, 8, 0), (9, 13, 1), "paper")
    return dial

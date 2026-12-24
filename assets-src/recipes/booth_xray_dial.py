"""A dial of the X-ray cabinet, turned to scrub the plate."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_xray_cabinet"
HANGS = (
    ("dial_upper", (124, 78, 2), (8, 8, 4), {"z": (-135, 135)}),
    ("dial_lower", (124, 54, 2), (8, 8, 4), {"z": (-135, 135)}),
)


def build():
    dial = Volume(16, 16, 4)
    disc(dial, 0, 0, 16, 1, 4, "brass")
    disc(dial, 3, 3, 10, 0, 2, "stone_dark")
    dial.box((7, 8, 0), (9, 13, 1), "paper")
    return dial

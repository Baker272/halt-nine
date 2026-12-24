"""The short hand."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_clock"
HANGS = (
    ("hour", (24, 32, 1), (9, 1, 0), {"z": (-360, 360)}),
)


def build():
    hand = Volume(10, 2, 1)
    hand.box((0, 0, 0), (10, 2, 1), "steel")
    hand.box((0, 0, 0), (2, 2, 1), "brass")
    return hand

"""The short hand."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: JOINT in the parent's voxels meets PIVOT in its own.
PARENT, JOINT, PIVOT = "booth_clock", (24, 32, 1), (9, 1, 0)


def build():
    hand = Volume(10, 2, 1)
    hand.box((0, 0, 0), (10, 2, 1), "steel")
    hand.box((0, 0, 0), (2, 2, 1), "brass")
    return hand

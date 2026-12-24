"""The long hand."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: JOINT in the parent's voxels meets PIVOT in its own.
PARENT, JOINT, PIVOT = "booth_clock", (24, 32, 1), (1, 1, 0)


def build():
    hand = Volume(2, 12, 1)
    hand.box((0, 0, 0), (2, 12, 1), "steel")
    return hand

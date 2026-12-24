"""The long hand."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_clock"
HANGS = (
    ("minute", (24, 32, 1), (1, 1, 0), {"z": (-360, 360)}),
)


def build():
    hand = Volume(2, 12, 1)
    hand.box((0, 0, 0), (2, 12, 1), "steel")
    return hand

"""One blank flap, split across the middle, with its two pins."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    flap = Volume(32, 42, 4)
    flap.box((1, 0, 0), (31, 42, 3), "paper")
    flap.box((1, 20, 0), (31, 21, 2), None)
    flap.box((1, 20, 2), (31, 21, 3), "stone_dark")
    for x in (0, 31):
        flap.box((x, 18, 1), (x + 1, 23, 4), "brass")
    return flap.trimmed()

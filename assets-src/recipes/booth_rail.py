"""A picture rail along the wall. It tiles sideways."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

LENGTH = 240


def build():
    strip = Volume(LENGTH, 8, 6)
    strip.box((0, 0, 2), (LENGTH, 8, 6), "wood")
    strip.box((0, 2, 0), (LENGTH, 6, 6), "wood")
    return strip

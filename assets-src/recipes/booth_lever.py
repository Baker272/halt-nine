"""The slotted base of the Board's lever."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    base = Volume(28, 14, 40)
    base.box((0, 0, 0), (28, 12, 40), "steel")
    base.box((2, 12, 4), (26, 14, 36), "brass")
    base.box((12, 10, 6), (16, 14, 34), None)
    return base.trimmed()

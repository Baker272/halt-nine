"""The body, post and dial of the platform scale."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    scale = Volume(72, 72, 48)
    scale.box((0, 0, 0), (72, 10, 48), "steel")
    scale.box((32, 10, 42), (40, 46, 46), "steel")
    disc(scale, 20, 40, 32, 38, 46, "brass")
    disc(scale, 23, 43, 26, 38, 39, "paper")
    for x, y in ((35, 66), (25, 55), (46, 55), (29, 63), (42, 63)):
        scale.box((x, y, 37), (x + 2, y + 2, 39), "steel")
    return scale.trimmed()

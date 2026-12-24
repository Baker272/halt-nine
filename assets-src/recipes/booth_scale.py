"""The body, post and dial of the platform scale."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


# The dial stands clear above the tallest bag on the plate.
DIAL = 82


def build():
    scale = Volume(72, DIAL + 32, 48)
    scale.box((0, 0, 0), (72, 10, 48), "steel")
    scale.box((32, 10, 42), (40, DIAL + 6, 46), "steel")
    disc(scale, 20, DIAL, 32, 38, 46, "brass")
    disc(scale, 23, DIAL + 3, 26, 38, 39, "paper")
    for x, y in ((35, 26), (25, 15), (46, 15), (29, 23), (42, 23)):
        scale.box((x, DIAL + y, 37), (x + 2, DIAL + y + 2, 39), "steel")
    return scale.trimmed()

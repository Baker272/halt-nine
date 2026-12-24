"""One side of a waiting carriage, in 5 cm voxels: dark panels, lit windows, snow on the roof."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 50
SPACES = ()
KIND = "prop"

LENGTH, HEIGHT = 180, 62


def build():
    side = Volume(LENGTH, HEIGHT, 4)
    side.box((0, 8, 2), (LENGTH, 52, 4), "leather_ink")
    for low in (20, 44):
        side.box((0, low, 1), (LENGTH, low + 2, 4), "tarnished_brass")
    side.box((0, 52, 0), (LENGTH, 57, 4), "stone_dark")
    side.box((0, 57, 0), (LENGTH, 60, 4), "snow")
    # Snow lies unevenly along the roof.
    for x in range(0, LENGTH, 13):
        side.box((x, 60, 0), (min(x + 5 + x % 7, LENGTH), 61, 4), "snow")
    side.box((0, 0, 3), (LENGTH, 8, 4), "stone_dark")
    for x in range(8, LENGTH - 8, 21):
        side.box((x, 25, 2), (x + 13, 42, 3), "carriage_light")
        side.box((x + 6, 25, 1), (x + 7, 42, 3), "leather_ink")
        side.box((x, 36, 1), (x + 13, 37, 3), "leather_ink")
    # Wheels in pairs under each end.
    for left in (14, 34, LENGTH - 46, LENGTH - 26):
        disc(side, left, 0, 12, 1, 3, "stone_dark")
        disc(side, left + 4, 4, 4, 0, 1, "steel")
    return side.trimmed()

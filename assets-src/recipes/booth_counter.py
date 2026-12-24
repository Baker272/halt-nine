"""The desk counter: oak top, panelled front, brass rail."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    counter = Volume(240, 56, 48)
    counter.box((0, 46, 0), (240, 56, 48), "wood")
    counter.box((4, 0, 6), (236, 46, 44), "leather_strap")
    for x in range(12, 220, 57):
        counter.box((x, 8, 5), (x + 45, 38, 6), "wood")
        counter.box((x + 4, 12, 5), (x + 41, 34, 6), "leather_strap")
    counter.box((0, 44, 0), (240, 46, 2), "brass")
    counter.box((4, 0, 5), (236, 4, 6), "brass")
    return counter.trimmed()

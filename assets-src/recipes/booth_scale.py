"""A platform scale with a round dial."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    scale = Volume(72, 72, 48)
    scale.box((0, 0, 0), (72, 10, 48), "steel")
    scale.box((2, 10, 2), (70, 12, 40), "tin")
    for x in range(8, 68, 8):
        scale.box((x, 11, 2), (x + 2, 12, 40), None)
    scale.box((32, 10, 42), (40, 46, 46), "steel")
    disc(scale, 20, 40, 32, 38, 46, "brass")
    disc(scale, 23, 43, 26, 38, 39, "paper")
    for x, y in ((35, 66), (25, 55), (46, 55), (29, 63), (42, 63)):
        scale.box((x, y, 37), (x + 2, y + 2, 39), "steel")
    for step in range(10):
        scale.box((35 + step // 2, 55 + step, 37), (37 + step // 2, 56 + step, 38), "enamel_signal_red")
    disc(scale, 33, 53, 6, 37, 39, "brass")
    return scale.trimmed()

"""A stub of candle in a tin saucer with a finger ring."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 17, 17, 12


def build():
    candle = Volume(WIDTH, HEIGHT, DEPTH)
    cylinder(candle, 0, 0, 12, 0, 3, "tin")
    cylinder(candle, 1, 1, 10, 1, 3, None)
    # The ring to carry it by.
    candle.box((12, 1, 5), (17, 7, 7), "tin")
    candle.box((12, 3, 5), (15, 5, 7), None)
    cylinder(candle, 3, 3, 6, 1, 13, "bread_crumb")
    # Two runs of wax and the burnt wick.
    candle.box((4, 7, 2), (5, 13, 3), "bread_crumb")
    candle.box((7, 10, 2), (8, 13, 3), "bread_crumb")
    candle.box((5, 13, 5), (6, 15, 6), "leather_ink")
    candle.box((6, 15, 5), (7, 16, 6), "leather_ink")
    return candle.trimmed()

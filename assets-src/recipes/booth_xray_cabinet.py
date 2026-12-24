"""The X-ray cabinet: an oak box around a dark glass plate, with two dials."""

from haltvox.shapes import disc, rounded
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    cabinet = Volume(140, 112, 44)
    rounded(cabinet, (0, 6, 4), (140, 108, 44), "wood", 4)
    cabinet.box((8, 22, 4), (108, 100, 14), None)
    cabinet.box((10, 24, 13), (106, 98, 14), "flask_glass")
    for low, high in (((6, 20), (110, 22)), ((6, 100), (110, 102)), ((6, 22), (8, 100)), ((108, 22), (110, 100))):
        cabinet.box((low[0], low[1], 3), (high[0], high[1], 6), "brass")
    for bottom in (70, 46):
        disc(cabinet, 116, bottom, 16, 1, 4, "brass")
        disc(cabinet, 119, bottom + 3, 10, 0, 2, "stone_dark")
        cabinet.box((123, bottom + 8, 0), (125, bottom + 13, 1), "paper")
    disc(cabinet, 120, 26, 8, 2, 4, "lamp_glass")
    for x in (6, 124):
        cabinet.box((x, 0, 8), (x + 10, 6, 40), "brass")
    for x in range(20, 100, 8):
        cabinet.box((x, 10, 4), (x + 4, 15, 5), None)
    return cabinet.trimmed()

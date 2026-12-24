"""The wall clock that the trains are never on time by."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    clock = Volume(48, 62, 10)
    disc(clock, 0, 8, 48, 2, 10, "wood")
    disc(clock, 4, 12, 40, 0, 4, "brass")
    disc(clock, 7, 15, 34, 0, 2, None)
    disc(clock, 7, 15, 34, 2, 3, "paper")
    for x, y in ((23, 45), (23, 17), (9, 31), (37, 31), (16, 43), (30, 43), (16, 19), (30, 19)):
        clock.box((x, y, 1), (x + 2, y + 2, 2), "steel")
    clock.box((23, 31, 1), (25, 43, 2), "steel")
    clock.box((14, 31, 1), (24, 33, 2), "steel")
    disc(clock, 22, 30, 4, 0, 2, "brass")
    clock.box((18, 0, 4), (30, 10, 8), "wood")
    disc(clock, 20, 0, 8, 2, 4, "brass")
    return clock.trimmed()

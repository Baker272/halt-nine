"""A twin-bell alarm clock."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    clock = Volume(24, 30, 10)
    disc(clock, 1, 2, 22, 1, 9, "brass")
    disc(clock, 3, 4, 18, 1, 8, None)
    disc(clock, 3, 4, 18, 2, 3, "paper")
    # Marks at the quarters, then the two hands.
    for x, y in ((11, 19), (11, 5), (4, 12), (18, 12)):
        clock.box((x, y, 1), (x + 2, y + 2, 2), "steel")
    clock.box((11, 12, 1), (13, 18, 2), "steel")
    clock.box((11, 12, 1), (17, 14, 2), "steel")
    for left in (1, 15):
        disc(clock, left, 21, 8, 3, 7, "brass")
    clock.box((11, 24, 4), (13, 29, 6), "steel")
    clock.box((8, 29, 4), (16, 30, 6), "steel")
    for left in (3, 18):
        clock.box((left, 0, 3), (left + 3, 5, 7), "brass")
    return clock.trimmed()

"""A brass pocket watch with a crown, a bow and a short length of chain."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 19, 18, 5


def build():
    watch = Volume(WIDTH, HEIGHT, DEPTH)
    disc(watch, 0, 0, 13, 1, DEPTH, "brass")
    disc(watch, 2, 2, 9, 1, 2, "paper")
    disc(watch, 2, 2, 9, 0, 1, None)
    # Two hands and the four quarter marks.
    watch.box((6, 6, 0), (7, 10, 1), "steel")
    watch.box((6, 6, 0), (9, 7, 1), "steel")
    for x, y in ((6, 10), (6, 2), (2, 6), (10, 6)):
        watch.set(x, y, 1, "steel")
    # Crown and bow.
    watch.box((5, 13, 2), (8, 14, 4), "brass")
    watch.box((4, 14, 2), (9, 18, 3), "brass")
    watch.box((5, 15, 2), (8, 17, 3), None)
    # The chain drops to one side and ends in a small bar.
    for x, y in ((9, 16), (10, 16), (11, 15), (12, 14), (13, 13), (14, 12), (14, 11), (15, 10), (15, 9), (16, 8), (16, 7), (16, 6), (16, 5), (16, 4)):
        watch.set(x, y, 2, "brass")
    watch.box((14, 2, 2), (19, 4, 4), "brass")
    return watch.trimmed()

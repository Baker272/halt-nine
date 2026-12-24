"""A soap tin with its lid off and leaning behind it, a worn bar of soap inside."""

from haltvox.shapes import rounded
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 16, 14, 8


def build():
    tin = Volume(WIDTH, HEIGHT, DEPTH)
    # The lid, upright at the back, with its pressed rim.
    rounded(tin, (0, 2, 6), (WIDTH, HEIGHT, DEPTH), "tin", 4)
    rounded(tin, (2, 4, 6), (WIDTH - 2, HEIGHT - 2, 7), None, 3)
    # The tray and the bar standing proud of it.
    tin.box((0, 0, 0), (WIDTH, 5, 6), "tin")
    tin.box((1, 1, 1), (WIDTH - 1, 5, 5), None)
    rounded(tin, (2, 1, 1), (WIDTH - 2, 8, 5), "straw", 2)
    for x in (0, WIDTH - 1):
        for z in (0, 5):
            tin.box((x, 0, z), (x + 1, 5, z + 1), None)
    return tin.trimmed()

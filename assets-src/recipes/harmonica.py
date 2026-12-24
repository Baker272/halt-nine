"""A mouth organ: two tin cover plates around a wooden comb."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 19, 7, 6


def build():
    organ = Volume(WIDTH, HEIGHT, DEPTH)
    organ.box((0, 2, 0), (WIDTH, 5, DEPTH), "wood")
    # The holes along the front.
    for x in range(2, WIDTH - 2, 2):
        organ.box((x, 3, 0), (x + 1, 4, 4), None)
    for low in (0, 5):
        organ.box((0, low, 1), (WIDTH, low + 2, DEPTH), "tin")
    for x in (0, WIDTH - 1):
        for y in (0, HEIGHT - 1):
            organ.box((x, y, 1), (x + 1, y + 1, DEPTH), None)
        for y in (1, 3, 5):
            organ.set(x, y, 0 if y == 3 else 1, "brass")
    organ.box((6, HEIGHT - 1, 2), (13, HEIGHT, 4), "steel")
    return organ.trimmed()

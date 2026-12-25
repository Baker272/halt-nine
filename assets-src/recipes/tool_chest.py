"""A joiner's wooden tool chest with iron corners and a broad carrying beam.

The lid is double and the beam is hollow.
"""

from haltvox.volume import Volume

VOXEL_MM = 5

WIDTH, HEIGHT, DEPTH = 84, 65, 34
BODY = 51
WALL = 3

SPACES = (
    ("main", "items", (8, 8, 6), (76, 39, 31)),
    ("double_lid", "hiding", (WALL, 41, WALL), (WIDTH - WALL, BODY - WALL, DEPTH - WALL)),
    ("hollow_handle", "hiding", (21, 56, 6), (63, 62, 28)),
)


def build():
    chest = Volume(WIDTH, HEIGHT, DEPTH)
    chest.box((0, 2, 0), (WIDTH, BODY, DEPTH), "wood")
    chest.box((WALL, 5, WALL), (WIDTH - WALL, BODY - WALL, DEPTH - WALL), None)
    # The board that makes the lid double.
    chest.box((WALL, 39, WALL), (WIDTH - WALL, 41, DEPTH - WALL), "wood")
    # Where the lid opens, then the iron on the corners.
    for z in (0, DEPTH - 1):
        chest.box((0, 40, z), (WIDTH, 41, z + 1), "leather_strap")
        for y in (15, 27):
            chest.box((0, y, z), (WIDTH, y + 1, z + 1), "leather_strap")
    for x in (0, WIDTH - 5):
        for y in (2, BODY - 5):
            for z in (0, DEPTH - 1):
                chest.box((x, y, z), (x + 5, y + 5, z + 1), "steel")
    for x in (8, WIDTH - 14):
        for z in (2, DEPTH - 8):
            chest.box((x, 0, z), (x + 6, 2, z + 6), "wood")
    chest.box((38, 36, 0), (46, 44, 1), "steel")
    chest.box((40, 37, 0), (44, 40, 1), "brass")
    # Two posts and the beam between them.
    for x in (15, WIDTH - 21):
        chest.box((x, BODY, 10), (x + 6, 55, 24), "wood")
    chest.box((19, 55, 4), (65, 64, 30), "wood")
    chest.box((21, 56, 6), (63, 62, 28), None)
    chest.box((19, 64, 14), (65, 65, 20), "leather_strap")
    return chest.trimmed()

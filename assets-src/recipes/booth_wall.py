"""One stretch of wall: upright painted boards with a shadow line between them.

It tiles sideways. A wall wider than 1.1 m is several of these side by side.
"""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

PLANK, PLANKS = 22, 10
HEIGHT = 250
# Where the paint has flaked to the wood: (x, y, width, height). Few, small and away from the cuts.
CHIPS = ((27, 61, 2, 3), (28, 64, 1, 2), (93, 188, 1, 4), (137, 33, 3, 1), (181, 142, 2, 2), (183, 144, 1, 1))


def build():
    boards = Volume(PLANK * PLANKS, HEIGHT, 2)
    boards.box((0, 0, 1), (PLANK * PLANKS, HEIGHT, 2), "painted_pine")
    for x in range(0, PLANK * PLANKS, PLANK):
        boards.box((x, 0, 0), (x + PLANK - 1, HEIGHT, 1), "painted_pine")
    for x, y, wide, high in CHIPS:
        boards.box((x, y, 0), (x + wide, y + high, 1), "wood")
    return boards

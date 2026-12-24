"""A shaving roll lying open: razor, brush and a round soap tin, each in its own strap."""

from haltvox.shapes import disc, stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 40, 28, 6

RAZOR = (
    "SSSSSSSS",
    "SSSSSSSS",
    "S.SSSS.S",
    "...SS...",
    "...SS...",
) + ("...bb...",) + ("...ww...", "..wwww..") * 7 + ("...bb...",)
BRUSH = (
    "..hhhhhh..",
    ".hhhhhhhh.",
    "hhhhhhhhhh",
    "hhhhhhhhhh",
    "hhhhhhhhhh",
    ".hhhhhhhh.",
    ".hhhhhhhh.",
    "..hhhhhh..",
    "..hhhhhh..",
    ".bbbbbbbb.",
    ".bbbbbbbb.",
    "...wwww...",
    "...wwww...",
    "..wwwwww..",
    ".wwwwwwww.",
    ".wwwwwwww.",
    "..wwwwww..",
)


def build():
    kit = Volume(WIDTH, HEIGHT, DEPTH)
    kit.box((0, 0, 4), (WIDTH, HEIGHT, DEPTH), "leather_strap")
    for x in (0, WIDTH - 1):
        for y in (0, HEIGHT - 1):
            kit.box((x, y, 4), (x + 1, y + 1, DEPTH), None)
    for x in range(2, WIDTH - 2, 3):
        for y in (1, HEIGHT - 2):
            kit.set(x, y, 4, "lining_linen")
    stencil(kit, RAZOR, {"S": "steel", "w": "wood", "b": "brass"}, 2, 4, left=3, bottom=3)
    stencil(kit, BRUSH, {"h": "bristle_horsehair", "b": "brass", "w": "wood"}, 0, 4, left=14, bottom=5)
    disc(kit, 26, 8, 12, 1, 4, "tin")
    disc(kit, 28, 10, 8, 1, 2, "lining_linen")
    for low, high in ((3, 11), (14, 24), (26, 38)):
        kit.box((low, 6, 1), (low + 1, 8, 4), "leather_oxblood")
        kit.box((high - 1, 6, 1), (high, 8, 4), "leather_oxblood")
    kit.box((3, 7, 1), (11, 8, 2), "leather_oxblood")
    return kit.trimmed()

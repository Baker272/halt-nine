"""A pair of hobnailed work boots, one a step behind the other."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

# Side view, toe to the left. L leather, c collar, s sole, n nail.
SIDE = (
    "............ccccccccccccc.",
    "............ccccccccccccc.",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "............LLLLLLLLLLLL..",
    "...........LLLLLLLLLLLLL..",
    "...........LLLLLLLLLLLLL..",
    "..........LLLLLLLLLLLLLL..",
    "..........LLLLLLLLLLLLLL..",
    ".........LLLLLLLLLLLLLLL..",
    "........LLLLLLLLLLLLLLLL..",
    "......LLLLLLLLLLLLLLLLLL..",
    "....LLLLLLLLLLLLLLLLLLLLL.",
    "..LLLLLLLLLLLLLLLLLLLLLLL.",
    ".LLLLLLLLLLLLLLLLLLLLLLLL.",
    "LLLLLLLLLLLLLLLLLLLLLLLLLL",
    "LLLLLLLLLLLLLLLLLLLLLLLLLL",
    "ssssssssssssssssssssssssss",
    "ssssssssssssssssssssssssss",
    "ssssssssssssssssssssssssss",
    "nsns.nsns.........snsnsnsn",
)
LEGEND = {"L": "boot_leather", "c": "leather_strap", "s": "wood", "n": "steel"}
THICK = 10


def _boot(boots, left, back):
    stencil(boots, SIDE, LEGEND, back + 1, back + THICK - 1, left=left)
    stencil(boots, SIDE[-5:], LEGEND, back, back + THICK, left=left)
    # Round the leg, then open it from the top.
    boots.box((left + 13, 12, back), (left + 23, 23, back + 1), "boot_leather")
    boots.box((left + 14, 10, back + 2), (left + 23, len(SIDE), back + THICK - 2), None)
    # Lacing up the front of the leg.
    for step, y in enumerate(range(9, 22, 3)):
        x = left + 13 - (1 if step < 2 else 0)
        boots.box((x, y, back), (x + 4, y + 1, back + 1), "lining_linen")
        boots.set(x + 4, y, back, "brass")


def build():
    boots = Volume(36, len(SIDE), THICK * 2 + 2)
    _boot(boots, 10, THICK + 2)
    _boot(boots, 0, 0)
    return boots.trimmed()

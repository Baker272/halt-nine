"""A pair of knitted mittens, one laid over the other."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

HAND = (
    ".....mmmmmm....",
    "...mmmmmmmmm...",
    "..mmmmmmmmmmm..",
    "..mmmmmmmmmmmm.",
    "..mmmmmmmmmmmm.",
    "..mmmmmmmmmmmm.",
    "mm.mmmmmmmmmmm.",
    "mmmmmmmmmmmmmm.",
    "mmmmmmmmmmmmmm.",
    ".mmmmmmmmmmmmm.",
    "..mmmmmmmmmmmm.",
    "...mmmmmmmmmmm.",
    "...mmmmmmmmmmm.",
    "...ssssssssss..",
    "...mmmmmmmmmm..",
    "...ccccccccccc.",
    "...ccccccccccc.",
    "...ccccccccccc.",
    "...ccccccccccc.",
)
LEGEND = {"m": "wool_rose", "s": "lining_linen", "c": "wool_steel_blue"}


def build():
    pair = Volume(26, 23, 8)
    stencil(pair, HAND, LEGEND, 4, 8, left=10, bottom=4)
    stencil(pair, HAND, LEGEND, 0, 4)
    return pair.trimmed()

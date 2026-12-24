"""Class A. A squat single-barrel signal-guard pistol of our own design."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

# Side view, muzzle to the left. G gunmetal, w wood, b brass.
SIDE = (
    "..G..........................G..",
    ".GGGGGGGGGGGGGGGGGGGGGGGGGGGGG..",
    "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG.",
    "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG",
    "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG.",
    "bbGGGGGGGGGGGGGGGGGGGGGGGGGGGG..",
    "GGGGGGGGGGGGGGGGGGGGGGGGGGGGG...",
    "....GGGGGGGGGGGGGGGGGGGGGGGG....",
    "............GGGGGGGGGGGGGGGG....",
    "............G......GGGGGGGGGG...",
    "............G...G..GGGGGGGGGG...",
    "............G..GG..GGGGGGGGGGG..",
    "............G.....GGGGGGGGGGGG..",
    ".............GGGGGGGGGGGGGGGGG..",
    "....................GGGGGGGGGGG.",
    "....................GGGGGGGGGGG.",
    ".....................GGGGGGGGGG.",
    ".....................GGGGGGGGGGG",
    "......................GGGGGGGGGG",
    "......................bbbbbbbbbb",
    "..........................b..b..",
    "..........................bbbb..",
)
GRIP = (
    "wwwwwww..",
    "wwwwwwww.",
    "wwwbbwww.",
    "wwwbbwww.",
    "wwwwwwwww",
    ".wwwwwwww",
    ".wwwwwwww",
    "..wwwwwww",
    "..wwwwwww",
)


def build():
    pistol = Volume(len(SIDE[0]), len(SIDE), 3)
    stencil(pistol, SIDE, {"G": "gunmetal", "b": "brass"}, 0, 3)
    for z in (0, 2):
        stencil(pistol, GRIP, {"w": "wood", "b": "brass"}, z, z + 1, left=21, bottom=3)
    # A long groove along the slide.
    pistol.box((5, 18, 0), (24, 19, 1), None)
    return pistol.trimmed()

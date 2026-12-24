"""Class B. A thin wire cage crowded with pale moths."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

MOTH = (
    "mm.....mm",
    "mmm...mmm",
    "mmmm.mmmm",
    "mmmmbmmmm",
    ".mmmbmmm.",
    "..mmbmm..",
    "..mm.mm..",
)


def build():
    cage = Volume(26, 34, 6)
    cage.box((0, 0, 0), (26, 1, 6), "wood")
    for x in (0, 25):
        cage.box((x, 1, 0), (x + 1, 30, 1), "brass")
        cage.box((x, 1, 5), (x + 1, 30, 6), "brass")
    cage.box((0, 29, 0), (26, 30, 1), "brass")
    cage.box((0, 29, 5), (26, 30, 6), "brass")
    cage.box((10, 30, 2), (16, 33, 4), "brass")
    cage.box((12, 30, 2), (14, 31, 4), None)
    for left, bottom, z in ((1, 1, 1), (9, 3, 2), (16, 1, 1), (4, 9, 3), (15, 10, 1), (1, 16, 2), (10, 17, 1), (16, 21, 2), (4, 23, 1)):
        stencil(cage, MOTH, {"m": "moth_scale", "b": "moth_scale"}, z, z + 3, left=left, bottom=bottom)
    cage.box((13, 1, 0), (14, 30, 1), "brass")
    return cage.trimmed()

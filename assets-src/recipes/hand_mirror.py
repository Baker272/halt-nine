"""A hand mirror with a brass rim and a turned wooden handle."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    mirror = Volume(20, 36, 4)
    disc(mirror, 0, 16, 20, 1, 4, "brass")
    disc(mirror, 2, 18, 16, 1, 2, None)
    disc(mirror, 2, 18, 16, 2, 3, "mirror_silver")
    mirror.box((8, 14, 1), (12, 17, 4), "brass")
    mirror.box((8, 0, 0), (12, 14, 4), "wood")
    mirror.box((7, 1, 0), (13, 4, 4), "wood")
    mirror.box((7, 11, 0), (13, 13, 4), "brass")
    return mirror.trimmed()

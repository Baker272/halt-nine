"""The heavy bottom bar of the window shutter, with its brass pull and lock plate."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
PARENT = "booth_shutter"
HANGS = (("foot", (3, 0, 2), (0, 0, 0), None),)


def build():
    foot = Volume(182, 8, 4)
    foot.box((0, 0, 1), (182, 8, 4), "stone_dark")
    foot.box((0, 6, 1), (182, 8, 2), "tarnished_brass")
    # The pull.
    for x in (80, 100):
        foot.box((x, 2, 0), (x + 2, 6, 1), "brass")
    foot.box((80, 2, 0), (102, 4, 1), "brass")
    # The lock plate.
    foot.box((150, 1, 0), (158, 7, 1), "brass")
    foot.box((153, 2, 0), (155, 5, 1), "stone_dark")
    return foot

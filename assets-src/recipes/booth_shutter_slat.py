"""One slat of the window shutter. The rig hangs ten of them, one above the other."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
PARENT = "booth_shutter"
# The joint of each, bottom first: the foot is 8 high and every slat 12.
HANGS = tuple((f"slat_{index + 1}", (3, 8 + 12 * index, 3), (0, 0, 0), None) for index in range(10))


def build():
    slat = Volume(182, 12, 3)
    slat.box((0, 0, 1), (182, 12, 3), "steel")
    # A raised middle and a dark seam, so each slat catches the lamp on its own.
    slat.box((0, 3, 0), (182, 10, 1), "steel")
    slat.box((0, 0, 1), (182, 1, 2), None)
    slat.box((0, 0, 2), (182, 1, 3), "stone_dark")
    slat.box((0, 11, 1), (182, 12, 2), "stone_dark")
    # Rivets near both ends.
    for x in (5, 175):
        slat.box((x, 5, 0), (x + 2, 7, 1), "tarnished_brass")
    return slat

"""A wooden tray for whatever comes out of the bag."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    tray = Volume(96, 10, 56)
    tray.box((0, 0, 0), (96, 9, 56), "wood")
    tray.box((3, 3, 3), (93, 9, 53), None)
    tray.box((4, 2, 4), (92, 3, 52), "velvet_plum")
    for x in (0, 92):
        for z in (0, 52):
            tray.box((x, 0, z), (x + 4, 10, z + 4), "brass")
    for x in (0, 93):
        tray.box((x, 4, 20), (x + 3, 7, 36), None)
    return tray.trimmed()

"""The REFUSE ink pad."""

from haltvox.booth import pad

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    return pad("refuse")

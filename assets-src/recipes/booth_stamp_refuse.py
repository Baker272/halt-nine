"""The REFUSE stamp."""

from haltvox.booth import stamp

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    return stamp("refuse")

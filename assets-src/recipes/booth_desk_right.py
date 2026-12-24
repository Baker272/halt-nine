"""The right third of the deep desk. See haltvox/desk.py."""

from haltvox.desk import part

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    return part(47, right_end=True)

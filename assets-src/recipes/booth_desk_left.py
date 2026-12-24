"""The left third of the deep desk. See haltvox/desk.py."""

from haltvox.desk import part

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    return part(11, left_end=True)

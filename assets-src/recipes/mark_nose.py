"""A scar across the nose."""

from haltvox.face import mark

VOXEL_MM = 25
SPACES = ()
KIND = "prop"

_VOLUME, _JOINT, _PIVOT = mark(((5, 8), (6, 7), (7, 6), (8, 5), (9, 4)))
WORN = ("nose", _JOINT, _PIVOT, None)


def build():
    return _VOLUME

"""A scar on the chin."""

from haltvox.face import mark

VOXEL_MM = 25
SPACES = ()
KIND = "prop"

_VOLUME, _JOINT, _PIVOT = mark(((4, 0), (5, 1), (6, 1), (7, 2), (8, 2)))
WORN = ("chin", _JOINT, _PIVOT, None)


def build():
    return _VOLUME

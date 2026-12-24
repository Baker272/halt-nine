"""A scar down the right cheek, on the viewer's left."""

from haltvox.face import mark

VOXEL_MM = 25
SPACES = ()
KIND = "prop"

_VOLUME, _JOINT, _PIVOT = mark(((1, 6), (2, 5), (2, 4), (3, 3)))
WORN = ("cheek", _JOINT, _PIVOT, None)


def build():
    return _VOLUME

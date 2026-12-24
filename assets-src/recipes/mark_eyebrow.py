"""A scar slanting through the left eyebrow, on the viewer's right."""

from haltvox.face import mark

VOXEL_MM = 25
SPACES = ()
KIND = "prop"

_VOLUME, _JOINT, _PIVOT = mark(((8, 11), (9, 10), (10, 10), (11, 9)))
WORN = ("eyebrow", _JOINT, _PIVOT, None)


def build():
    return _VOLUME

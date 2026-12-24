"""A flat cap with a short peak."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    canvas.box((-1, 13, 1), (15, 15, 14), "stone_dark")
    canvas.box((0, 15, 3), (14, 16, 13), "stone_dark")
    canvas.box((2, 13, -4), (12, 14, 1), "stone_dark")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("flat_cap", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

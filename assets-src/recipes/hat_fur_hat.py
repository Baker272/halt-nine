"""A tall fur hat with ear flaps."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    canvas.box((-2, 12, -2), (16, 15, 15), "bristle_horsehair")
    canvas.box((-1, 15, -1), (15, 19, 14), "bristle_horsehair")
    canvas.box((1, 19, 1), (13, 20, 12), "bristle_horsehair")
    for x in (-3, 14):
        canvas.box((x, 3, 4), (x + 3, 13, 11), "bristle_horsehair")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("fur_hat", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

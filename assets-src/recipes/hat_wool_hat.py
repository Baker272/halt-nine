"""A knitted hat with a turned band and a bobble."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    canvas.box((-1, 12, -1), (15, 14, 14), "lining_linen")
    canvas.box((-1, 14, 0), (15, 16, 13), "painted_wood_blue")
    canvas.box((1, 16, 2), (13, 18, 11), "painted_wood_blue")
    canvas.box((5, 18, 5), (9, 21, 9), "lining_linen")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("wool_hat", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

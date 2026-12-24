"""An oilcloth rain hood with a point at the back."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    canvas.box((-2, -1, 0), (16, 16, 15), "oilcloth_teal")
    canvas.box((-1, 16, 1), (15, 17, 15), "oilcloth_teal")
    # The opening: the whole face stays clear.
    canvas.box((0, -1, -2), (14, 14, 13), None)
    for step in range(5):
        canvas.box((1 + step, 17 + step, 8 + step), (13 - step, 18 + step, 16 + step // 2), "oilcloth_teal")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("rain_hood", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

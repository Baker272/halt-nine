"""A felt hat with a narrow brim, a tall dented crown and a red band."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    for x in range(-3, 17):
        for z in range(-3, 17):
            if (x - 7) * (x - 7) + (z - 7) * (z - 7) <= 100:
                canvas.box((x, 13, z), (x + 1, 14, z + 1), "leather_strap")
    canvas.box((0, 14, 1), (14, 21, 13), "leather_strap")
    canvas.box((0, 15, 1), (14, 16, 13), "enamel_signal_red")
    canvas.box((5, 20, 1), (9, 21, 13), None)
    canvas.box((-1, 12, 1), (15, 14, 14), "leather_strap")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("felt_hat", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

"""A straw hat with a very wide brim and a low crown."""

from haltvox.face import HAT_TURNS, Canvas, hat

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def _make():
    canvas = Canvas()
    for reach, y in ((13, 13),):
        for x in range(-6, 20):
            for z in range(-6, 20):
                if (x - 7) * (x - 7) + (z - 7) * (z - 7) <= reach * reach:
                    canvas.box((x, y, z), (x + 1, y + 1, z + 1), "straw")
    canvas.box((0, 14, 1), (14, 19, 13), "straw")
    canvas.box((0, 15, 1), (14, 16, 13), "book_cloth_verdigris")
    canvas.box((-1, 12, 1), (15, 14, 14), "straw")
    return hat(canvas)


_VOLUME, _JOINT, _PIVOT = _make()
WORN = ("straw_hat", _JOINT, _PIVOT, HAT_TURNS)


def build():
    return _VOLUME

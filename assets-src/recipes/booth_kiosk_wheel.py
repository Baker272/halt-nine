"""One spoked wheel of the Kiosk trolley. The rig hangs four."""

from haltvox.shapes import inside_ellipse
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
PARENT = "booth_kiosk"
_ROLL = {"z": (-180, 180)}
HANGS = tuple(
    (name, (x, 12, z), (12, 12, 2), _ROLL)
    for name, x, z in (
        ("wheel_front_left", 27, 5),
        ("wheel_front_right", 163, 5),
        ("wheel_back_left", 27, 75),
        ("wheel_back_right", 163, 75),
    )
)


def build():
    wheel = Volume(24, 24, 4)
    for y in range(24):
        for x in range(24):
            if not inside_ellipse(x, y, 24, 24):
                continue
            tyre = not (2 <= x < 22 and 2 <= y < 22 and inside_ellipse(x - 2, y - 2, 20, 20))
            spoke = x in (11, 12) or y in (11, 12) or abs(x - y) == 0 or x + y == 23
            if tyre:
                wheel.box((x, y, 0), (x + 1, y + 1, 4), "stone_dark")
            elif spoke:
                wheel.box((x, y, 1), (x + 1, y + 1, 3), "wood")
    wheel.box((9, 9, 0), (15, 15, 4), "brass")
    return wheel

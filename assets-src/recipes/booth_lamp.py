"""The desk lamp: the one warm light in the booth."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    lamp = Volume(56, 72, 36)
    cylinder(lamp, 30, 6, 22, 0, 3, "brass")
    cylinder(lamp, 34, 10, 14, 3, 6, "brass")
    lamp.box((39, 6, 15), (43, 58, 19), "brass")
    lamp.box((18, 56, 15), (43, 60, 19), "brass")
    # A wide enamel shade, open underneath, with the bulb showing below it.
    for step, wide in enumerate((32, 30, 26, 22, 16, 10)):
        cylinder(lamp, 18 - wide // 2 + 2, 17 - wide // 2, wide, 48 + step * 2, 50 + step * 2, "book_cloth_verdigris")
    cylinder(lamp, 6, 3, 28, 48, 50, None)
    cylinder(lamp, 14, 11, 12, 42, 52, "lamp_glass")
    return lamp.trimmed()

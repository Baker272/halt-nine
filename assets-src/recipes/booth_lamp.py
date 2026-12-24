"""The foot and bent arm of the desk lamp."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    lamp = Volume(56, 60, 36)
    cylinder(lamp, 30, 6, 22, 0, 3, "brass")
    cylinder(lamp, 34, 10, 14, 3, 6, "brass")
    lamp.box((39, 6, 15), (43, 58, 19), "brass")
    lamp.box((18, 56, 15), (43, 60, 19), "brass")
    return lamp.trimmed()

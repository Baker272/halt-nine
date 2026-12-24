"""The same tin as the peaches, opened and empty, its lid bent back."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS, HEIGHT = 18, 22


def build():
    tin = Volume(ACROSS, HEIGHT + 8, ACROSS)
    cylinder(tin, 0, 0, ACROSS, 0, HEIGHT, "tin")
    cylinder(tin, 1, 1, ACROSS - 2, 1, HEIGHT, None)
    for step in range(8):
        narrow = 2 if step == 7 else 1 if step == 6 else 0
        tin.box((4 + narrow, HEIGHT + step, ACROSS - 5 + step // 2), (14 - narrow, HEIGHT + step + 1, ACROSS - 4 + step // 2), "tin")
    tin.box((4, HEIGHT - 1, ACROSS - 5), (14, HEIGHT, ACROSS - 1), "tin")
    return tin.trimmed()

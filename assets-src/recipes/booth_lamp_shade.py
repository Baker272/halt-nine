"""The shade and bulb, the one warm light in the booth. It swings from the arm."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_lamp"
HANGS = (
    ("shade", (2, 60, 11), (16, 18, 16), {"x": (-20, 20), "z": (-20, 20)}),
)


def build():
    shade = Volume(34, 20, 34)
    for step, wide in enumerate((32, 30, 26, 22, 16, 10)):
        cylinder(shade, 17 - wide // 2, 17 - wide // 2, wide, 6 + step * 2, 8 + step * 2, "book_cloth_verdigris")
    cylinder(shade, 3, 3, 28, 6, 8, None)
    cylinder(shade, 11, 11, 12, 0, 10, "lamp_glass")
    return shade.trimmed()

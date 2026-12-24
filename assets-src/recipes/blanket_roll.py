"""A rolled blanket with two straps. The spiral shows on the ends."""

from haltvox.shapes import inside_ellipse
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

LENGTH, ACROSS = 44, 18


def build():
    roll = Volume(LENGTH, ACROSS + 1, ACROSS + 1)
    for y in range(ACROSS):
        for z in range(ACROSS):
            if inside_ellipse(z, y, ACROSS, ACROSS):
                roll.box((0, y, z), (LENGTH, y + 1, z + 1), "wool_steel_blue")
            ring = (2 * z + 1 - ACROSS) ** 2 + (2 * y + 1 - ACROSS) ** 2
            if 36 <= ring <= 80 or 170 <= ring <= 230:
                for x in (0, LENGTH - 1):
                    roll.set(x, y, z, "lining_linen")
    # A pale stripe near each end, then the straps standing proud.
    for x in (3, LENGTH - 6):
        for y in range(ACROSS):
            for z in range(ACROSS):
                if roll.get(x, y, z):
                    roll.box((x, y, z), (x + 3, y + 1, z + 1), "lining_linen")
    for x in (11, LENGTH - 14):
        for y in range(ACROSS + 1):
            for z in range(ACROSS + 1):
                if inside_ellipse(z, y, ACROSS + 1, ACROSS + 1) and not inside_ellipse(z - 1, y - 1, ACROSS - 1, ACROSS - 1):
                    roll.box((x, y, z), (x + 3, y + 1, z + 1), "leather_strap")
        roll.box((x, 8, 0), (x + 3, 11, 1), "brass")
    return roll.trimmed()

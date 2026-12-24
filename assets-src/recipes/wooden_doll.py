"""A painted nesting doll of our own: round body, round head, scarf and apron."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

# Width at each height, from the base to the crown.
PROFILE = (10, 12, 14, 14, 14, 14, 14, 14, 12, 12, 10, 8, 8, 10, 12, 12, 12, 12, 12, 10, 8, 4)


def build():
    doll = Volume(14, len(PROFILE), 14)
    for y, wide in enumerate(PROFILE):
        inset = (14 - wide) // 2
        cylinder(doll, inset, inset, wide, y, y + 1, "painted_wood_blue" if y >= 12 else "enamel_signal_red")
    def paint(x, y, material):
        front = next(z for z in range(14) if doll.get(x, y, z))
        doll.set(x, y, front, material)
    for x in range(4, 10):
        for y in range(2, 10):
            paint(x, y, "lining_linen")
        for y in range(13, 19):
            paint(x, y, "bread_crumb")
    for x, y in ((5, 16), (8, 16), (6, 14), (7, 14)):
        paint(x, y, "leather_strap")
    for x, y in ((6, 5), (7, 5), (6, 6), (7, 6)):
        paint(x, y, "book_cloth_verdigris")
    doll.box((0, 11, 0), (14, 12, 14), None)
    cylinder(doll, 3, 3, 8, 11, 12, "brass")
    return doll.trimmed()

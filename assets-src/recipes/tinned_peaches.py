"""A full tin: metal walls, fruit and syrup inside, a paper label with a peach on it."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS, HEIGHT = 18, 22


def build():
    tin = Volume(ACROSS, HEIGHT, ACROSS)
    cylinder(tin, 0, 0, ACROSS, 0, HEIGHT, "tin")
    cylinder(tin, 1, 1, ACROSS - 2, 1, HEIGHT - 4, "preserved_fruit")
    cylinder(tin, 1, 1, ACROSS - 2, HEIGHT - 4, HEIGHT - 1, None)
    # A sunken lid inside the top rim.
    cylinder(tin, 2, 2, ACROSS - 4, HEIGHT - 2, HEIGHT - 1, "tin")
    cylinder(tin, 2, 2, ACROSS - 4, HEIGHT - 1, HEIGHT, None)
    # The label is the outer skin of the wall, between the rims.
    for x in range(tin.size[0]):
        for z in range(tin.size[2]):
            column = tin.get(x, 4, z)
            edge = column and any(
                not (0 <= x + dx < ACROSS and 0 <= z + dz < ACROSS and tin.get(x + dx, 4, z + dz)) for dx, dz in ((1, 0), (-1, 0), (0, -1), (0, 1)))
            if edge:
                tin.box((x, 4, z), (x + 1, HEIGHT - 4, z + 1), "paper")
                tin.box((x, 4, z), (x + 1, 6, z + 1), "enamel_signal_red")
    for x in range(4, 14):
        for y in range(8, 17):
            front = next(z for z in range(tin.size[2]) if tin.get(x, y, z))
            if (2 * x - 17) ** 2 + (2 * y - 24) ** 2 <= 70:
                tin.set(x, y, front, "preserved_fruit")
            if y >= 15 and 9 <= x <= 11:
                tin.set(x, y, front, "book_cloth_verdigris")
    return tin.trimmed()

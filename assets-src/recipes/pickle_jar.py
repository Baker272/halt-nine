"""A jar of pickles. Glass ribs let the pickles show between them."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS = 16


def build():
    jar = Volume(ACROSS, 25, ACROSS)
    cylinder(jar, 0, 0, ACROSS, 0, 19, "flask_glass")
    cylinder(jar, 1, 1, ACROSS - 2, 1, 18, "pickle_green")
    # Window cut in the front wall, so the pickles are seen.
    for x in range(3, 13):
        for y in range(3, 16):
            front = next(z for z in range(ACROSS) if jar.get(x, y, z))
            jar.set(x, y, front, None)
            if x in (6, 9) or y in (9,):
                jar.set(x, y, front + 1, "flask_glass")
    cylinder(jar, 2, 2, ACROSS - 4, 19, 21, "flask_glass")
    cylinder(jar, 1, 1, ACROSS - 2, 21, 24, "tin")
    jar.box((6, 24, 6), (10, 25, 10), "tin")
    return jar.trimmed()

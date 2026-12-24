"""Ice grown into the two lower corners of the left pane. It stands just behind the glass bars."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

WIDTH, HEIGHT = 85, 58
# How far the ice reaches in from each corner.
REACH = (46, 34)


def build():
    ice = Volume(WIDTH, HEIGHT, 1)
    for x in range(WIDTH):
        for y in range(HEIGHT):
            for side, reach in zip((x, WIDTH - 1 - x), REACH):
                finger = (5 if side % 7 == 0 else 0) + (6 if y % 9 == 4 else 0) + (3 if (side + y) % 5 == 0 else 0)
                if min(side, y) * 3 + side + y < reach + finger:
                    ice.set(x, y, 0, "snow")
    return ice.trimmed()

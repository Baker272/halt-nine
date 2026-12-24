"""The frame of the split-flap Board: fifteen wells, five across and three down."""

from haltvox.shapes import rounded
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


# One well holds one booth_flap. The first well's lower left corner and the step to the next.
FIRST, STEP, WELL = (13, 13), (36, 46), (32, 42)


def build():
    frame = Volume(202, 164, 14)
    rounded(frame, (0, 0, 2), (202, 160, 14), "steel", 5)
    for column in range(5):
        for row in range(3):
            x, y = FIRST[0] + column * STEP[0], FIRST[1] + row * STEP[1]
            frame.box((x - 2, y - 2, 2), (x + WELL[0] + 2, y + WELL[1] + 2, 3), "brass")
            frame.box((x, y, 0), (x + WELL[0], y + WELL[1], 9), None)
    for x in (4, 194):
        for y in (4, 152):
            frame.box((x, y, 0), (x + 4, y + 4, 2), "brass")
    for x in (60, 130):
        frame.box((x, 160, 6), (x + 12, 164, 10), "brass")
    return frame.trimmed()

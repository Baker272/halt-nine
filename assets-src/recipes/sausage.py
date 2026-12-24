"""A horseshoe of cured sausage tied at both ends."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS = 30


def build():
    ring = Volume(ACROSS, ACROSS, 6)
    for y in range(ACROSS):
        for x in range(ACROSS):
            reach = (2 * x + 1 - ACROSS) ** 2 + (2 * y + 1 - ACROSS) ** 2
            opening = y > 17 and 11 <= x <= 18
            if opening or not 15 ** 2 <= reach <= ACROSS ** 2:
                continue
            edge = not 18 ** 2 <= reach <= 27 ** 2
            ring.box((x, y, 1 if edge else 0), (x + 1, y + 1, 5 if edge else 6), "cured_meat")
    # String at the two ends and three flecks of fat on the face.
    for x in (10, 19):
        for y in range(18, ACROSS):
            if ring.get(x - 1 if x == 19 else x + 1, y, 2):
                ring.box((x, y, 2), (x + 1, y + 1, 4), "lining_linen")
    for x, y in ((4, 14), (8, 5), (21, 5), (25, 16), (15, 2)):
        if ring.get(x, y, 0):
            ring.box((x, y, 0), (x + 2, y + 1, 1), "bread_crumb")
    return ring.trimmed()

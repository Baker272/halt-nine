"""Class A. A switch-house key blank, still uncut: ring, shaft and a solid square bit."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    key = Volume(40, 18, 3)
    for y in range(18):
        for x in range(18):
            reach = (2 * x + 1 - 18) ** 2 + (2 * y + 1 - 18) ** 2
            if 9 ** 2 <= reach <= 18 ** 2:
                key.box((x, y, 0), (x + 1, y + 1, 3), "rail_iron")
    key.box((17, 7, 0), (40, 11, 3), "rail_iron")
    key.box((19, 6, 0), (21, 12, 3), "brass")
    key.box((29, 0, 0), (39, 7, 3), "rail_iron")
    return key.trimmed()

"""Class B. A flat can of lamp oil with a screw spout and a carrying loop, no duty strip."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    can = Volume(24, 34, 6)
    can.box((0, 0, 0), (24, 26, 6), "tin")
    can.box((1, 1, 0), (23, 25, 6), "lamp_oil")
    for step in range(11):
        can.box((3 + step, 2 + step * 2, 0), (5 + step, 4 + step * 2, 1), "tin")
        can.box((19 - step, 2 + step * 2, 0), (21 - step, 4 + step * 2, 1), "tin")
    can.box((3, 26, 1), (8, 31, 5), "brass")
    can.box((2, 31, 1), (9, 33, 5), "brass")
    can.box((11, 26, 2), (13, 34, 4), "tin")
    can.box((20, 26, 2), (22, 34, 4), "tin")
    can.box((11, 32, 2), (22, 34, 4), "tin")
    return can.trimmed()

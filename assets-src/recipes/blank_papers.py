"""Class B. A fanned stack of blank forms under one band."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    stack = Volume(34, 38, 3)
    for sheet, z in enumerate((2, 1, 0)):
        left = 6 - sheet * 3
        stack.box((left, sheet, z), (left + 24, sheet + 34, z + 1), "blank_stock")
    stack.box((0, 14, 0), (24, 18, 1), "leather_strap")
    for x, y in ((21, 34), (22, 35), (23, 36), (23, 35), (22, 36), (21, 36)):
        stack.set(x, y, 0, None)
    return stack.trimmed()

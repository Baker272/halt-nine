"""The wall bracket the bell hangs from."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    bracket = Volume(20, 14, 26)
    bracket.box((4, 0, 24), (16, 14, 26), "wood")
    bracket.box((8, 0, 8), (12, 3, 24), "steel")
    for step in range(10):
        bracket.box((9, 3 + step, 23 - step), (11, 4 + step, 24 - step), "steel")
    return bracket.trimmed()

"""Class B. Five violet ampoules strapped together. The label has an empty box where the seal goes."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

COUNT, WIDE, STEP = 5, 5, 6
HEIGHT, DEPTH = 20, 3


def build():
    pack = Volume(COUNT * STEP - 1, HEIGHT, DEPTH)
    for i in range(COUNT):
        x = i * STEP
        pack.box((x + 1, 0, 0), (x + WIDE - 1, 16, DEPTH), "physic_violet")
        pack.box((x, 1, 1), (x + WIDE, 15, DEPTH - 1), "physic_violet")
        pack.box((x + 2, 16, 1), (x + 3, 17, 2), "physic_violet")
        pack.box((x + 1, 17, 1), (x + 4, HEIGHT, 2), "physic_violet")
    pack.box((0, 4, 0), (pack.size[0], 11, 1), "lining_linen")
    pack.box((0, 4, DEPTH - 1), (pack.size[0], 11, DEPTH), "lining_linen")
    # The stamp box is drawn and left blank.
    pack.box((11, 5, 0), (18, 10, 1), "enamel_signal_red")
    pack.box((12, 6, 0), (17, 9, 1), "paper")
    return pack.trimmed()

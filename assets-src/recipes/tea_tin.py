"""A square tea tin with a knobbed lid, half full of leaves."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 12, 18, 10


def build():
    tin = Volume(WIDTH, HEIGHT, DEPTH)
    tin.box((0, 0, 0), (WIDTH, 14, DEPTH), "tin")
    tin.box((1, 1, 1), (WIDTH - 1, 13, DEPTH - 1), None)
    tin.box((1, 1, 1), (WIDTH - 1, 8, DEPTH - 1), "boot_leather")
    # A painted label with a single leaf on it.
    tin.box((0, 2, 0), (WIDTH, 11, 1), "book_cloth_verdigris")
    for y, low, high in ((4, 5, 7), (5, 4, 8), (6, 4, 8), (7, 4, 8), (8, 5, 7), (9, 6, 7)):
        tin.box((low, y, 0), (high, y + 1, 1), "paper")
    tin.box((5, 3, 0), (6, 8, 1), "book_cloth_verdigris")
    # Lid and knob.
    tin.box((0, 14, 0), (WIDTH, 16, DEPTH), "leather_strap")
    tin.box((4, 16, 3), (8, 18, 7), "brass")
    return tin.trimmed()

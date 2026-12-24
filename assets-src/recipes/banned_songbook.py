"""Class B. A wide, thin songbook bound with cord. Ruled lines and dots, no readable music."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    book = Volume(36, 26, 3)
    book.box((0, 0, 0), (36, 24, 3), "songsheet_cloth")
    for y in range(2, 23, 4):
        book.box((2, y, 0), (4, y + 2, 3), None)
        book.box((0, y, 1), (4, y + 1, 2), "lining_linen")
    # A bell struck through: the song the Line will not hear.
    for y, half in zip(range(17, 7, -1), (1, 2, 3, 4, 4, 4, 4, 5, 6, 7)):
        book.box((19 - half, y, 0), (19 + half, y + 1, 1), "paper")
    book.box((18, 6, 0), (20, 7, 1), "paper")
    for step in range(16):
        book.box((11 + step, 4 + step, 0), (13 + step, 5 + step, 1), "enamel_signal_red")
    book.box((27, 23, 1), (30, 26, 2), "wool_rose")
    return book.trimmed()

"""Class A. A tall narrow account book, strapped and clasped, with torn index tabs."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    book = Volume(22, 40, 6)
    book.box((0, 0, 0), (19, 40, 6), "ledger_crimson")
    book.box((2, 1, 1), (19, 39, 5), None)
    # Only the page edges show pale; the leaves themselves are the ledger's red-ruled stock.
    book.box((2, 1, 1), (18, 39, 5), "ledger_crimson")
    for y in (1, 38):
        book.box((2, y, 1), (18, y + 1, 5), "paper")
    book.box((17, 1, 1), (18, 39, 5), "paper")
    for y in (31, 23, 15):
        book.box((18, y, 2), (22, y + 4, 4), "ledger_crimson")
    for y in (8, 30):
        book.box((0, y, 0), (19, y + 2, 1), "leather_strap")
    book.box((15, 7, 0), (19, 11, 1), "brass")
    book.box((4, 34, 0), (14, 36, 1), "brass")
    return book.trimmed()

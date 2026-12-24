"""A thick clothbound book with brass corners and a diamond emblem of our own."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 24, 32, 9


def build():
    book = Volume(WIDTH, HEIGHT, DEPTH)
    # Covers, spine on the left, then the page block set in from the other three edges.
    book.box((0, 0, 0), (WIDTH, HEIGHT, DEPTH), "book_cloth_verdigris")
    book.box((3, 0, 2), (WIDTH, HEIGHT, DEPTH - 2), None)
    book.box((3, 1, 2), (WIDTH - 1, HEIGHT - 1, DEPTH - 2), "paper")
    for z in (0, DEPTH - 1):
        book.box((0, 0, z), (1, HEIGHT, z + 1), None)
        for y in (6, 24):
            book.box((1, y, z), (3, y + 2, z + 1), "brass")
    for x_step in range(5):
        for y_step in range(5 - x_step):
            x = WIDTH - 1 - x_step
            for y in (y_step, HEIGHT - 1 - y_step):
                book.set(x, y, 0, "brass")
    for y in range(12, 25):
        for x in range(7, 20):
            reach = abs(x - 13) + abs(y - 18)
            if reach in (5, 6) or reach <= 1:
                book.set(x, y, 0, "brass")
    # A ribbon marking a page.
    book.box((14, 0, 4), (16, 1, 5), "enamel_signal_red")
    return book.trimmed()

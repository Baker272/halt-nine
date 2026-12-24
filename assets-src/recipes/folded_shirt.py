"""A work shirt folded square, collar up, held by a paper band."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 34, 40, 8


def build():
    shirt = Volume(WIDTH, HEIGHT, DEPTH)
    shirt.box((0, 0, 2), (WIDTH, HEIGHT - 3, DEPTH), "cotton_ochre")
    shirt.box((2, 2, 1), (WIDTH - 2, HEIGHT - 5, 2), "cotton_ochre")
    # Soft shoulders and hem.
    for x in (0, WIDTH - 1):
        for y in (0, HEIGHT - 4):
            shirt.box((x, y, 2), (x + 1, y + 1, DEPTH), None)
    # Collar: two points falling away from the neck.
    for step in range(8):
        y = HEIGHT - 2 - step
        shirt.box((9 + step // 2, y, 0), (17 - step, y + 1, 3), "lining_linen")
        shirt.box((17 + step, y, 0), (25 - step // 2, y + 1, 3), "lining_linen")
    shirt.box((11, HEIGHT - 2, 2), (23, HEIGHT, DEPTH - 1), "lining_linen")
    # Placket and buttons.
    shirt.box((15, 2, 0), (19, HEIGHT - 9, 1), "cotton_ochre")
    for y in (20, 26):
        shirt.box((16, y, 0), (18, y + 2, 1), "wood")
    # The band it was folded into.
    shirt.box((0, 7, 1), (WIDTH, 15, 2), "paper")
    shirt.box((15, 7, 0), (19, 15, 1), "paper")
    shirt.box((13, 10, 0), (21, 12, 1), "enamel_signal_red")
    return shirt.trimmed()

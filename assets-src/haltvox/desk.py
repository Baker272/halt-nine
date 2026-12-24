"""The one deep desk, built as three parts that stand side by side.

A model side may be at most 256 voxels, and the desk is 720 wide, so it is cut in three. Each part
is WIDTH wide. The front panelling and the board seams carry across the cuts, and each part has
its own wear, so nothing on the top repeats. Only what can be seen is solid, to keep the files small.
"""

from .shapes import inside_ellipse
from .volume import Volume

WIDTH, HEIGHT, DEPTH = 240, 56, 144
TOP = HEIGHT - 1
# The long boards of the top meet along these lines.
SEAMS = (36, 72, 108)


def _numbers(seed):
    """A small fixed sequence, so every machine draws the same wear."""
    state = seed
    while True:
        state = (state * 1103515245 + 12345) % 2147483648
        yield state >> 16


def _wear(desk, seed, ring):
    draw = _numbers(seed)
    # Where one board of a row ends and the next begins.
    for low, high in zip((0,) + SEAMS, SEAMS + (DEPTH,)):
        x = 20 + next(draw) % (WIDTH - 40)
        desk.box((x, TOP, low), (x + 1, HEIGHT, high), "boot_leather")
    # Short scratches along the grain.
    for _ in range(16):
        length = 3 + next(draw) % 10
        x = 2 + next(draw) % (WIDTH - 16)
        z = 3 + next(draw) % (DEPTH - 6)
        desk.box((x, TOP, z), (x + length, HEIGHT, z + 1), "boot_leather")
    if ring:
        left, front, across = ring
        for z in range(across):
            for x in range(across):
                inner = 0 < x < across - 1 and 0 < z < across - 1 and inside_ellipse(x - 1, z - 1, across - 2, across - 2)
                # A ring left by a mug, broken where the mug did not quite touch.
                if inside_ellipse(x, z, across, across) and not inner and not (x > across // 2 and z < across // 3):
                    desk.set(left + x, TOP, front + z, "boot_leather")


def part(seed, left_end=False, right_end=False, ring=None):
    desk = Volume(WIDTH, HEIGHT, DEPTH)
    # The top, its thick front edge and the brass rail under it.
    desk.box((0, HEIGHT - 2, 0), (WIDTH, HEIGHT, DEPTH), "wood")
    desk.box((0, 46, 0), (WIDTH, HEIGHT - 2, 6), "wood")
    desk.box((0, 44, 0), (WIDTH, 46, 2), "brass")
    for low in SEAMS:
        desk.box((0, TOP, low), (WIDTH, HEIGHT, low + 1), "boot_leather")
    # The panelled front, at the same spacing across the cuts.
    low_x, high_x = 4 if left_end else 0, WIDTH - 4 if right_end else WIDTH
    desk.box((low_x, 0, 6), (high_x, 46, 8), "leather_strap")
    for x in range(6, WIDTH, 60):
        desk.box((x, 8, 5), (x + 48, 38, 6), "wood")
        desk.box((x + 4, 12, 5), (x + 44, 34, 6), "leather_strap")
    desk.box((low_x, 0, 5), (high_x, 4, 6), "brass")
    # The two outer ends get a side and a thick edge.
    if left_end:
        desk.box((0, 46, 0), (2, HEIGHT - 2, DEPTH), "wood")
        desk.box((low_x, 0, 6), (low_x + 2, 46, DEPTH), "leather_strap")
    if right_end:
        desk.box((WIDTH - 2, 46, 0), (WIDTH, HEIGHT - 2, DEPTH), "wood")
        desk.box((high_x - 2, 0, 6), (high_x, 46, DEPTH), "leather_strap")
    _wear(desk, seed, ring)
    return desk

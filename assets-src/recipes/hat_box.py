"""A round hat box standing on its rim: striped card, a leather edge and a strap to carry it.

Its front is the lid. The round padding above and beside the open room hides things.
"""

from haltvox.volume import Volume

VOXEL_MM = 5

WIDTH, BODY, DEPTH = 70, 64, 36
HEIGHT = BODY + 4

SPACES = (
    ("main", "items", (13, 13, 4), (57, 51, 32)),
    ("crown_pad", "hiding", (18, 52, 3), (52, 59, 32)),
    ("side_padding", "hiding", (60, 18, 3), (65, 46, 32)),
)


def _inside(x, y, shrink):
    """True when the middle of cell (x, y) is inside the outline, drawn in by shrink voxels."""
    wide, high = WIDTH - 2 * shrink, BODY - 2 * shrink
    dx, dy = abs(2 * x + 1 - WIDTH), abs(2 * y + 1 - BODY)
    return dx**3 * high**3 + dy**3 * wide**3 <= wide**3 * high**3


def build():
    box = Volume(WIDTH, HEIGHT, DEPTH)
    for x in range(WIDTH):
        for y in range(BODY):
            if not _inside(x, y, 0):
                continue
            stripe = "bread_crumb" if x % 10 < 6 else "wool_rose"
            box.box((x, y, 1), (x + 1, y + 1, DEPTH - 1), stripe)
            # The two round faces sit inside a leather edge.
            face = stripe if _inside(x, y, 3) else "leather_strap"
            for z in (0, DEPTH - 1):
                box.set(x, y, z, face)
            if _inside(x, y, 2):
                box.box((x, y, 2), (x + 1, y + 1, DEPTH - 2), "lining_linen")
            if _inside(x, y, 3):
                box.box((x, y, 3), (x + 1, y + 1, DEPTH - 3), None)
    # Where the lid meets the box.
    for x in range(WIDTH):
        for y in range(BODY):
            if _inside(x, y, 0) and not _inside(x, y, 1):
                box.set(x, y, 9, "leather_strap")
    # Flat feet, so it stands, and the strap.
    for left in (16, WIDTH - 24):
        box.box((left, 0, 5), (left + 8, 2, DEPTH - 5), "leather_strap")
    for left in (24, WIDTH - 28):
        box.box((left, BODY - 1, 14), (left + 4, HEIGHT - 1, 22), "leather_strap")
    box.box((24, HEIGHT - 1, 14), (WIDTH - 24, HEIGHT, 22), "leather_strap")
    box.box((31, BODY - 14, 0), (39, BODY - 7, 1), "brass")
    return box.trimmed()

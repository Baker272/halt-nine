"""A doctor's bag: ink leather, sloped shoulders, a brass frame and clasp, two loop handles."""

from haltvox.volume import Volume

VOXEL_MM = 5

WIDTH, HEIGHT, DEPTH = 76, 60, 36
TOP = 46

SPACES = (
    ("main", "items", (12, 10, 6), (64, 38, 31)),
    ("false_bottom", "hiding", (8, 4, 4), (68, 10, 31)),
    ("back_wall", "hiding", (12, 10, 31), (64, 32, 33)),
    ("front_pocket", "hiding", (20, 10, 3), (56, 32, 6)),
)


def _inset(y):
    """How far each side leans in at this height."""
    return max(0, (y - 24) // 3) + (1 if y < 3 else 0)


def build():
    bag = Volume(WIDTH, HEIGHT, DEPTH)
    for y in range(2, TOP):
        side = _inset(y)
        front = max(0, (y - 32) // 2)
        bag.box((side, y, front), (WIDTH - side, y + 1, DEPTH - front), "leather_ink")
    for y in range(4, TOP - 2):
        side = _inset(y) + 2
        front = max(0, (y - 32) // 2) + 2
        bag.box((side, y, front), (WIDTH - side, y + 1, DEPTH - front), "lining_linen")
    # The inside is one tall room with sloped ends.
    for y in range(4, TOP - 3):
        side = _inset(y) + 4
        front = max(0, (y - 32) // 2) + 3
        bag.box((side, y, front), (WIDTH - side, y + 1, DEPTH - max(front, 2)), None)
    side = _inset(TOP - 1)
    bag.box((side - 1, TOP - 2, 6), (WIDTH - side + 1, TOP + 1, DEPTH - 6), "brass")
    bag.box((side + 1, TOP - 2, 8), (WIDTH - side - 1, TOP + 1, DEPTH - 8), "leather_ink")
    bag.box((34, TOP - 7, 6), (42, TOP + 1, 7), "brass")
    bag.box((36, TOP - 5, 5), (40, TOP - 2, 6), "steel")
    for z in (9, DEPTH - 12):
        for x in (24, 49):
            bag.box((x, TOP, z), (x + 3, TOP + 10, z + 3), "leather_strap")
        bag.box((24, TOP + 10, z), (52, TOP + 13, z + 3), "leather_strap")
    for x in (8, WIDTH - 14):
        for z in (4, DEPTH - 8):
            bag.box((x, 0, z), (x + 6, 2, z + 4), "brass")
    # Stitched seams down the front.
    for y in range(6, 32, 3):
        for x in (14, WIDTH - 15):
            bag.set(x, y, 0, "lining_linen")
    return bag.trimmed()

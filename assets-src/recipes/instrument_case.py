"""A case for a long-necked instrument, nearly 60 cm long, standing on its long side."""

from haltvox.shapes import rounded
from haltvox.volume import Volume

VOXEL_MM = 5

WIDTH, HEIGHT, DEPTH = 118, 52, 30
# The wide end holds the body, the narrow end the neck.
BODY = 66
NECK_LOW, NECK_HIGH = 12, 42

SPACES = (
    ("body", "items", (6, 10, 7), (62, 46, 26)),
    ("neck", "items", (66, 16, 9), (112, 38, 26)),
    ("lining_floor", "hiding", (12, 5, 4), (56, 10, 26)),
    ("lid_lining", "hiding", (8, 10, 4), (60, 44, 7)),
    ("rosin_box", "hiding", (68, 16, 4), (104, 38, 9)),
)


def _solid(case, inset, material):
    rounded(case, (inset, 2 + inset, inset), (BODY + 4 - inset, HEIGHT - inset, DEPTH - inset), material, 8 - inset)
    rounded(case, (BODY - 4, NECK_LOW + inset, inset), (WIDTH - inset, NECK_HIGH - inset, DEPTH - inset), material, 6 - inset)


def build():
    case = Volume(WIDTH, HEIGHT + 8, DEPTH)
    _solid(case, 0, "leather_pine")
    _solid(case, 2, "velvet_plum")
    _solid(case, 3, None)
    # Seam, corner plates, latches, handle, two feet.
    for x in range(WIDTH):
        for y in range(HEIGHT):
            if case.get(x, y, 15) and any(
                not (0 <= x + dx < WIDTH and 0 <= y + dy < HEIGHT and case.get(x + dx, y + dy, 15))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
            ):
                case.set(x, y, 15, "brass")
    for x in (20, 46, 92):
        top = max(y for y in range(HEIGHT) if case.get(x, y, 0))
        case.box((x, top - 6, 0), (x + 5, top + 1, 1), "brass")
        case.box((x + 1, top - 4, 0), (x + 4, top - 2, 1), "steel")
    for x in (28, 40):
        case.box((x, HEIGHT - 1, 13), (x + 3, HEIGHT + 4, 17), "brass")
    case.box((28, HEIGHT + 4, 13), (43, HEIGHT + 7, 17), "leather_strap")
    for x in (12, 100):
        bottom = min(y for y in range(HEIGHT) if case.get(x, y, 6))
        case.box((x, 0, 6), (x + 6, bottom, DEPTH - 6), "brass")
    # A luggage tag, tied through the neck end.
    case.box((74, 23, 0), (90, 33, 1), "paper")
    case.box((74, 30, 0), (90, 33, 1), "enamel_signal_red")
    case.box((77, 26, 0), (86, 27, 1), "steel")
    return case.trimmed()

"""A travelling suitcase, 48 cm wide, with a real inside."""

from haltvox.volume import Volume

VOXEL_MM = 5

WIDTH, HEIGHT, DEPTH = 96, 68, 32
FEET = 2
TOP = 60
SHELL = 2
SEAM = DEPTH // 2
_FLOOR = FEET + SHELL + 1
_INSIDE_LOW = (6, _FLOOR, SHELL + 1)
_INSIDE_HIGH = (WIDTH - 6, TOP - SHELL - 1, DEPTH - SHELL - 1)

SPACES = (
    ("main", "items", (_INSIDE_LOW[0], _FLOOR + 6, _INSIDE_LOW[2] + 3), (_INSIDE_HIGH[0], _INSIDE_HIGH[1] - 3, _INSIDE_HIGH[2])),
    ("false_bottom", "hiding", _INSIDE_LOW, (_INSIDE_HIGH[0], _FLOOR + 6, _INSIDE_HIGH[2])),
    ("double_front", "hiding", (_INSIDE_LOW[0], _FLOOR + 6, _INSIDE_LOW[2]), (_INSIDE_HIGH[0], _INSIDE_HIGH[1] - 3, _INSIDE_LOW[2] + 3)),
)


def _rounded_box(case, inset, material, corner):
    """A box with stepped side edges, so the outline is not a brick."""
    low = (inset, FEET + inset, inset)
    high = (WIDTH - inset, TOP - inset, DEPTH - inset)
    for step in range(corner + 1):
        cut = corner - step
        case.box((low[0] + cut, low[1] + step, low[2]), (high[0] - cut, high[1] - step, high[2]), material)


def _shell(case):
    _rounded_box(case, 0, "leather_oxblood", 3)
    _rounded_box(case, SHELL, "lining_linen", 2)
    _rounded_box(case, SHELL + 1, None, 2)


def _is_rim(case, x, y, z):
    """True for shell voxels on the outline seen from the front."""
    if not case.get(x, y, z):
        return False
    return any(
        not (0 <= x + dx < WIDTH and FEET <= y + dy < TOP and case.get(x + dx, y + dy, z))
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
    ) and min(x, WIDTH - 1 - x, y - FEET, TOP - 1 - y) < SHELL


def _seam(case):
    # Two halves meet at a brass lip that runs right round.
    rim = [(x, y) for x in range(WIDTH) for y in range(FEET, TOP) if _is_rim(case, x, y, SEAM)]
    for x, y in rim:
        case.set(x, y, SEAM, "brass")
        case.set(x, y, SEAM - 1, "leather_strap")


def _soften_front_and_back(case):
    for z in (0, DEPTH - 1):
        rim = [(x, y) for x in range(WIDTH) for y in range(FEET, TOP) if _is_rim(case, x, y, z)]
        for x, y in rim:
            case.set(x, y, z, None)


def _straps(case):
    for x in (18, WIDTH - 18 - 6):
        for z in (0, DEPTH - 1):
            case.box((x, FEET, z), (x + 6, TOP, z + 1), "leather_strap")
        case.box((x, TOP - 1, 0), (x + 6, TOP, DEPTH), "leather_strap")
        # Buckle: a brass frame with the strap showing through.
        case.box((x - 1, 38, 0), (x + 7, 46, 1), "brass")
        case.box((x + 1, 40, 0), (x + 5, 44, 1), "leather_strap")


def _corners(case):
    for right in (False, True):
        for top in (False, True):
            for z in (0, DEPTH - 1):
                for a in range(11):
                    for b in range(11 - a):
                        x = WIDTH - 1 - a if right else a
                        y = TOP - 1 - b if top else FEET + b
                        if case.get(x, y, z):
                            case.set(x, y, z, "brass")


def _latches_and_handle(case):
    for x in (32, WIDTH - 32 - 8):
        case.box((x, TOP - 1, SEAM - 4), (x + 8, TOP + 1, SEAM + 4), "brass")
        case.box((x + 2, TOP, SEAM - 2), (x + 6, TOP + 1, SEAM + 2), "steel")
    for x in (40, WIDTH - 40 - 3):
        case.box((x, TOP - 1, SEAM - 2), (x + 3, TOP + 4, SEAM + 2), "brass")
    case.box((40, TOP + 4, SEAM - 2), (WIDTH - 40, TOP + 7, SEAM + 2), "leather_strap")
    case.box((42, TOP + 7, SEAM - 1), (WIDTH - 42, TOP + 8, SEAM + 1), "leather_strap")


def _feet(case):
    for x in (6, WIDTH - 6 - 5):
        for z in (4, DEPTH - 4 - 4):
            case.box((x, 0, z), (x + 5, FEET, z + 4), "brass")


def _labels(case):
    # Invented transit labels: a paper tag with a red band, and a round verdigris seal.
    case.box((30, 12, 0), (52, 26, 1), "paper")
    case.box((30, 21, 0), (52, 24, 1), "enamel_signal_red")
    case.box((33, 16, 0), (46, 17, 1), "steel")
    case.box((33, 14, 0), (42, 15, 1), "steel")
    for x in range(53, 67):
        for y in range(26, 40):
            distance = (x - 59) ** 2 + (y - 32) ** 2
            if distance <= 38:
                case.set(x, y, 0, "paper" if 12 < distance <= 22 else "book_cloth_verdigris")


def _contents(case):
    # Everything stands in the "main" space, clear of both hiding places.
    floor = _FLOOR + 6
    back = DEPTH - SHELL - 1
    case.box((8, floor, 7), (44, floor + 9, back - 2), "wool_steel_blue")
    case.box((10, floor + 9, 8), (42, floor + 14, back - 3), "lining_linen")
    # A book: cloth covers around paper pages.
    case.box((50, floor, 8), (68, floor + 6, 24), "book_cloth_verdigris")
    case.box((51, floor + 1, 7), (68, floor + 5, 23), "paper")
    # An empty tin, so the X-ray shows its walls and nothing inside.
    case.box((74, floor, 9), (86, floor + 14, 21), "tin")
    case.box((75, floor + 1, 10), (85, floor + 13, 20), None)


def build():
    case = Volume(WIDTH, HEIGHT, DEPTH)
    _shell(case)
    _seam(case)
    _soften_front_and_back(case)
    _straps(case)
    _corners(case)
    _latches_and_handle(case)
    _feet(case)
    _labels(case)
    _contents(case)
    return case

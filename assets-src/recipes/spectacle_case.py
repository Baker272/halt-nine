"""An open spectacle case: round wire spectacles resting in front of the raised lid."""

from haltvox.shapes import inside_ellipse, rounded
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

WIDTH, HEIGHT, DEPTH = 19, 12, 7


def _ring(case, left, bottom):
    """One round wire rim, seven voxels across."""
    for y in range(7):
        for x in range(7):
            if inside_ellipse(x, y, 7, 7) and not (0 < x < 6 and 0 < y < 6 and inside_ellipse(x - 1, y - 1, 5, 5)):
                case.set(left + x, bottom + y, 0, "steel")


def build():
    case = Volume(WIDTH, HEIGHT, DEPTH)
    # The lid stands at the back, the tray lies in front of it.
    rounded(case, (0, 3, 5), (WIDTH, HEIGHT, DEPTH), "leather_pine", 3)
    case.box((0, 0, 0), (WIDTH, 3, DEPTH), "leather_pine")
    case.box((1, 1, 1), (WIDTH - 1, 3, DEPTH - 2), "lining_linen")
    case.box((2, 2, 1), (WIDTH - 2, 3, DEPTH - 2), None)
    _ring(case, 2, 2)
    _ring(case, 10, 2)
    case.box((9, 6, 0), (10, 7, 1), "steel")
    return case.trimmed()

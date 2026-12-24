"""A sample passenger in nine rigid parts, to settle the parts format. Not built into content yet.

Each part has a parent, a joint (a point in the parent's voxels) and a pivot (the matching point in
its own voxels). A child's corner sits at parent corner + joint - pivot, and it turns about that point.
The root, the hips, has no parent.
"""

from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume

VOXEL_MM = 25
KIND = "prop"
SPACES = ()


def _block(size, fills, corner=0, material=None):
    part = Volume(*size)
    if material:
        rounded(part, (0, 0, 0), size, material, corner)
    for low, high, fill in fills:
        part.box(low, high, fill)
    return part


def _leg():
    return _block((8, 30, 11), [((1, 4, 3), (7, 30, 10), "wool_steel_blue"), ((0, 0, 0), (8, 5, 11), "boot_leather"), ((0, 0, 0), (8, 1, 11), "wood")])


def _arm():
    return _block((6, 30, 8), [((0, 5, 1), (6, 30, 7), "leather_pine"), ((0, 5, 1), (6, 7, 7), "lining_linen"), ((1, 0, 2), (5, 5, 6), "skin_umber")])


def _torso():
    torso = _block((20, 28, 13), [((2, 26, 3), (18, 28, 11), "lining_linen")])
    rounded(torso, (0, 0, 1), (20, 27, 13), "leather_pine", 3)
    torso.box((9, 0, 1), (11, 26, 2), "leather_strap")
    for y in (4, 10, 16, 22):
        torso.box((9, y, 0), (11, y + 2, 1), "brass")
    return torso


def _head():
    head = _block((14, 14, 13), [], 3, "skin_umber")
    for x in (3, 9):
        head.box((x, 7, 0), (x + 2, 9, 1), "stone_dark")
    head.box((5, 3, 0), (9, 4, 1), "leather_strap")
    # A scarf up the back and under the chin.
    head.box((2, 0, 1), (12, 2, 13), "cotton_ochre")
    return head


def _hat():
    hat = Volume(22, 9, 22)
    cylinder(hat, 0, 0, 22, 0, 2, "leather_strap")
    cylinder(hat, 4, 4, 14, 2, 9, "leather_strap")
    cylinder(hat, 4, 4, 14, 2, 4, "enamel_signal_red")
    return hat


def _trunk():
    """The luggage hand: the hand and what it carries, as one part."""
    trunk = _block((10, 24, 24), [((3, 18, 10), (7, 24, 14), "skin_umber"), ((4, 16, 8), (6, 19, 16), "brass")])
    trunk.box((0, 0, 0), (10, 16, 24), "leather_oxblood")
    for z in (4, 18):
        trunk.box((0, 0, z), (10, 16, z + 2), "leather_strap")
    return trunk


def parts():
    """Slot to (volume, parent, joint, pivot), parents before children."""
    coat = _block((20, 10, 13), [((0, 0, 1), (20, 10, 13), "leather_pine"), ((0, 7, 1), (20, 9, 13), "leather_strap"), ((8, 7, 0), (12, 9, 1), "brass")])
    return {
        "hips": (coat, None, None, None),
        "torso": (_torso(), "hips", (10, 10, 7), (10, 0, 7)),
        "head": (_head(), "torso", (10, 28, 7), (7, 0, 7)),
        "hat": (_hat(), "head", (7, 12, 7), (11, 0, 11)),
        "arm_left": (_arm(), "torso", (0, 25, 7), (6, 29, 4)),
        "arm_right": (_arm(), "torso", (20, 25, 7), (0, 29, 4)),
        "leg_left": (_leg(), "hips", (5, 1, 7), (4, 29, 7)),
        "leg_right": (_leg(), "hips", (15, 1, 7), (4, 29, 7)),
        "luggage": (_trunk(), "arm_right", (3, 1, 4), (5, 22, 12)),
    }


def build():
    """The parts put together, for review."""
    corners = {}
    placed = []
    for slot, (volume, parent, joint, pivot) in parts().items():
        corner = (0, 0, 0) if parent is None else tuple(corners[parent][a] + joint[a] - pivot[a] for a in range(3))
        corners[slot] = corner
        placed += [(tuple(corner[a] + voxel[a] for a in range(3)), voxel[3]) for voxel in ((x, y, z, m) for x, y, z, m in volume.solid())]
    low = [min(at[a] for at, _ in placed) for a in range(3)]
    high = [max(at[a] for at, _ in placed) for a in range(3)]
    body = Volume(*(high[a] - low[a] + 1 for a in range(3)))
    for at, material in placed:
        body.set_id(*(at[a] - low[a] for a in range(3)), material)
    return body

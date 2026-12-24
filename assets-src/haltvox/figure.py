"""A passenger's body in rigid parts. Each recipe picks the proportions and clothes.

The hips are the root. Every other part has a joint (a point in its parent's voxels), a pivot (the
matching point in its own) and the limits it can turn through. Hats and face marks are not part of a
body: the case decides them, and they fit every head (see haltvox.face). The right arm ends at the
cuff, and the empty hand below it is where the screen hangs the real bag.
"""

from .shapes import rounded
from .volume import Volume

VOXEL_MM = 25

# Degrees each part can turn around its pivot, lowest then highest. Positive X tips the top away.
TURNS = {
    "torso": {"x": (-15, 10), "z": (-8, 8)},
    "head": {"x": (-25, 20), "y": (-45, 45), "z": (-12, 12)},
    "arm_left": {"x": (-45, 75), "z": (-25, 5)},
    "arm_right": {"x": (-45, 75), "z": (-5, 25)},
    "leg_left": {"x": (-35, 35)},
    "leg_right": {"x": (-35, 35)},
    "luggage": {"x": (-30, 30), "z": (-12, 12)},
}

# The same for everyone, so that one hat point and one set of marks fit all six.
HEAD = (14, 14, 13)
CROWN = (7, 14, 7)
HAND = (4, 5, 4)
# A real bag hangs from the hand, so it needs this much room above the soles. About 35 cm.
BAG_ROOM = 14


def block(size, material, corner=0):
    part = Volume(*size)
    rounded(part, (0, 0, 0), size, material, corner)
    return part


def _leg(width, height, depth, cloth, boot):
    leg = Volume(width, height, depth)
    leg.box((1, 4, 3), (width - 1, height, depth - 1), cloth)
    leg.box((0, 0, 0), (width, 5, depth), boot)
    leg.box((0, 0, 0), (width, 1, depth), "wood")
    return leg


def _arm(width, height, sleeve, cuff, skin, left):
    """A sleeve with a rounded shoulder, a crease at the elbow and a turned-back cuff."""
    arm = Volume(width, height, 8)
    arm.box((0, 5, 1), (width, height, 7), sleeve)
    outer = 0 if left else width - 1
    arm.box((outer, height - 1, 1), (outer + 1, height, 7), None)
    arm.box((outer, height - 2, 1), (outer + 1, height - 1, 2), None)
    arm.box((outer, height - 2, 6), (outer + 1, height - 1, 7), None)
    elbow = 5 + (height - 5) // 2
    arm.box((0, elbow, 1), (width, elbow + 1, 2), None)
    arm.box((0, 5, 0), (width, 7, 8), cuff)
    if skin:
        arm.box((1, 0, 2), (width - 1, 5, 6), skin)
        # Rounded finger ends, and a thumb on the side of the body.
        for z in (2, 5):
            arm.box((1, 0, z), (width - 1, 1, z + 1), None)
        arm.box((width - 1, 2, 2), (width, 4, 4), skin)
    return arm


def _hand(skin):
    """The empty hand that holds the bag, with a line between the fingers."""
    hand = block(HAND, skin, 1)
    hand.box((1, 0, 0), (2, 3, 1), None)
    return hand


def collar(chest, shirt, lapel):
    """An open collar on the front of a torso: the shirt one voxel deeper, a lapel on each side."""
    wide, high, _ = chest.size
    middle = wide // 2
    for step in range(7):
        y = high - 1 - step
        half = max(1, 4 - step // 2)
        for x in range(middle - half - 2, middle + half + 2):
            if not chest.get(x, y, 0):
                continue
            if middle - half <= x < middle + half:
                chest.set(x, y, 0, None)
                chest.set(x, y, 1, shirt)
            else:
                chest.set(x, y, 0, lapel)


def buttons(chest, material, count):
    """A short row of buttons under the collar."""
    wide, high, _ = chest.size
    for i in range(count):
        chest.set(wide // 2 + 1, high - 10 - i * 4, 0, material)


def head(skin, hair):
    """A plain face, the same for everyone, with enough hair to look finished without a hat."""
    wide, high, deep = HEAD
    part = block(HEAD, skin, 3)
    for x, y, z, _ in list(part.solid()):
        cap = y >= high - 2
        back = z >= deep - 3 and y >= 4
        side = (x < 1 or x >= wide - 1) and z >= 6 and y >= 6
        if cap or back or side:
            part.set(x, y, z, hair)
    for x in (3, 9):
        part.box((x, 7, 0), (x + 2, 9, 1), "stone_dark")
    part.box((5, 3, 0), (9, 4, 1), "leather_strap")
    return part


def figure(*, leg, torso, hips, arm, skin, hair, trousers, boots, coat, cuff, skirt=None, shirt=None, button=None):
    """Returns (name, volume, parent, joint, pivot, turns) for the eight parts, parents first.

    leg is (width, height), torso and hips are (width, height, depth), arm is (width, height).
    skirt may dress the hips.
    """
    hip_wide, hip_high, hip_deep = hips
    chest_wide, chest_high, chest_deep = torso
    leg_wide, leg_high = leg
    arm_wide, arm_high = arm
    pelvis = block(hips, coat)
    pelvis.box((0, hip_high - 3, 0), (hip_wide, hip_high - 1, hip_deep), "leather_strap")
    if skirt:
        skirt(pelvis)
    chest = block(torso, coat, 3)
    middle = hip_deep // 2
    if shirt:
        collar(chest, shirt, cuff)
    if button:
        buttons(chest, button, 3)
    shins = _leg(leg_wide, leg_high, 11, trousers, boots)
    hand = _hand(skin)
    parts = [
        ("hips", pelvis, None, None, None),
        ("torso", chest, "hips", (hip_wide // 2, hip_high, middle), (chest_wide // 2, 0, chest_deep // 2)),
        ("head", head(skin, hair), "torso", (chest_wide // 2, chest_high, chest_deep // 2), (HEAD[0] // 2, 0, CROWN[2])),
        ("arm_left", _arm(arm_wide, arm_high, coat, cuff, skin, left=True), "torso", (0, chest_high - 3, chest_deep // 2), (arm_wide, arm_high - 1, 4)),
        ("arm_right", _arm(arm_wide, arm_high, coat, cuff, None, left=False), "torso", (chest_wide, chest_high - 3, chest_deep // 2), (0, arm_high - 1, 4)),
        ("leg_left", shins, "hips", (hip_wide // 4, 1, middle), (leg_wide // 2, leg_high - 1, 7)),
        ("leg_right", shins, "hips", (hip_wide - hip_wide // 4, 1, middle), (leg_wide // 2, leg_high - 1, 7)),
        ("luggage", hand, "arm_right", (arm_wide // 2, 5, 4), (HAND[0] // 2, HAND[1], HAND[2] // 2)),
    ]
    return [part + (TURNS.get(part[0]),) for part in parts]


def corners(parts):
    """Where each part's lower corner sits when the figure stands still."""
    at = {}
    for name, _, parent, joint, pivot, _ in parts:
        at[name] = (0, 0, 0) if parent is None else tuple(at[parent][a] + joint[a] - pivot[a] for a in range(3))
    return at


def stance_problems(person, parts):
    """A passenger stands on their feet, with room for a bag under the hand."""
    at = corners(parts)
    lowest = {name: at[name][1] + min(y for _, y, _, _ in volume.solid()) for name, volume, *_ in parts}
    soles = lowest["leg_left"]
    problems = []
    if lowest["leg_right"] != soles or min(lowest.values()) < soles:
        problems.append(f"{person}: does not stand on both feet, something reaches lower")
    if lowest["luggage"] - soles < BAG_ROOM:
        problems.append(f"{person}: the hand is too low to carry a bag clear of the ground")
    return problems


def assemble(parts, extras=()):
    """The parts put together standing still, for review pictures.

    extras are (volume, corner) pairs placed relative to the head, for hats and marks.
    """
    at = corners(parts)
    placed = []
    pieces = [(volume, at[name]) for name, volume, *_ in parts]
    pieces += [(volume, tuple(at["head"][a] + corner[a] for a in range(3))) for volume, corner in extras]
    for volume, corner in pieces:
        for x, y, z, material in volume.solid():
            placed.append(((corner[0] + x, corner[1] + y, corner[2] + z), material))
    low = [min(p[a] for p, _ in placed) for a in range(3)]
    high = [max(p[a] for p, _ in placed) for a in range(3)]
    body = Volume(*(high[a] - low[a] + 1 for a in range(3)))
    for p, material in placed:
        body.set_id(*(p[a] - low[a] for a in range(3)), material)
    return body

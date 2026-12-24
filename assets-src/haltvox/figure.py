"""A passenger in nine rigid parts. Each recipe picks the proportions, clothes, hat and luggage.

The hips are the root. Every other part has a joint (a point in its parent's voxels), a pivot (the
matching point in its own) and the limits it can turn through.
"""

from .shapes import rounded
from .volume import Volume

VOXEL_MM = 25

# Degrees each part can turn around its pivot, lowest then highest.
TURNS = {
    "torso": {"x": (-10, 15), "z": (-8, 8)},
    "head": {"x": (-20, 25), "y": (-45, 45), "z": (-12, 12)},
    "hat": {"x": (-8, 8), "z": (-8, 8)},
    "arm_left": {"x": (-60, 60), "z": (-25, 5)},
    "arm_right": {"x": (-60, 60), "z": (-5, 25)},
    "leg_left": {"x": (-35, 35)},
    "leg_right": {"x": (-35, 35)},
    "luggage": {"x": (-30, 30), "z": (-12, 12)},
}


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


def _arm(width, height, sleeve, cuff, skin):
    arm = Volume(width, height, 8)
    arm.box((0, 5, 1), (width, height, 7), sleeve)
    arm.box((0, 5, 1), (width, 7, 7), cuff)
    arm.box((1, 0, 2), (width - 1, 5, 6), skin)
    return arm


def head(width, height, skin):
    """A plain face: two eyes and a level mouth, the same for everyone."""
    part = block((width, height, 13), skin, 3)
    middle = width // 2
    for x in (middle - 4, middle + 2):
        part.box((x, height // 2, 0), (x + 2, height // 2 + 2, 1), "stone_dark")
    part.box((middle - 2, 3, 0), (middle + 2, 4, 1), "leather_strap")
    return part


def figure(*, leg, torso, hips, arm, skin, trousers, boots, coat, cuff, face, hat, hat_rest, luggage, grip, skirt=None):
    """Returns (name, volume, parent, joint, pivot, turns) for the nine parts, parents first.

    leg is (width, height), torso and hips are (width, height, depth), arm is (width, height).
    face is a head volume, hat is a volume, hat_rest the point of the hat that sits on the crown.
    luggage is a volume and grip the point of it the hand holds. skirt may dress the hips.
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
    head_wide, head_high, _ = face.size
    middle = hip_deep // 2
    shins = _leg(leg_wide, leg_high, 11, trousers, boots)
    limb = _arm(arm_wide, arm_high, coat, cuff, skin)
    parts = [
        ("hips", pelvis, None, None, None),
        ("torso", chest, "hips", (hip_wide // 2, hip_high, middle), (chest_wide // 2, 0, chest_deep // 2)),
        ("head", face, "torso", (chest_wide // 2, chest_high, chest_deep // 2), (head_wide // 2, 0, 7)),
        ("hat", hat, "head", (head_wide // 2, head_high, 7), hat_rest),
        ("arm_left", limb, "torso", (0, chest_high - 3, chest_deep // 2), (arm_wide, arm_high - 1, 4)),
        ("arm_right", limb, "torso", (chest_wide, chest_high - 3, chest_deep // 2), (0, arm_high - 1, 4)),
        ("leg_left", shins, "hips", (hip_wide // 4, 1, middle), (leg_wide // 2, leg_high - 1, 7)),
        ("leg_right", shins, "hips", (hip_wide - hip_wide // 4, 1, middle), (leg_wide // 2, leg_high - 1, 7)),
        ("luggage", luggage, "arm_right", (arm_wide // 2, 1, 4), grip),
    ]
    return [part + (TURNS.get(part[0]),) for part in parts]


def assemble(parts):
    """The parts put together standing still, for review pictures."""
    corners, placed = {}, []
    for name, volume, parent, joint, pivot, _ in parts:
        corner = (0, 0, 0) if parent is None else tuple(corners[parent][a] + joint[a] - pivot[a] for a in range(3))
        corners[name] = corner
        for x, y, z, material in volume.solid():
            placed.append(((corner[0] + x, corner[1] + y, corner[2] + z), material))
    low = [min(at[a] for at, _ in placed) for a in range(3)]
    high = [max(at[a] for at, _ in placed) for a in range(3)]
    body = Volume(*(high[a] - low[a] + 1 for a in range(3)))
    for at, material in placed:
        body.set_id(*(at[a] - low[a] for a in range(3)), material)
    return body

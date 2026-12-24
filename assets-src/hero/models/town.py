"""The town in 10 cm voxels. Stand-ins for the picture: the real buildings come with the town's own phase."""

import numpy as np

from haltvox.shapes import cylinder, disc

from ..palette import PictureVolume

VOXEL_MM = 100
EAVE = 3
# How far the snow line shifts along a roof.
_DRIFT = (0, 0, 0, 1, 1, 2, 2, 2, 3, 3, 3, 3, 2, 2, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 2, 2, 1, 1)


def _window(house, left, bottom, wide, high, lit, side="front"):
    """A framed window with a cross bar and snow on the sill."""
    glass = "window_lit" if lit else "window_dark"
    size_z = house.size[2]

    def paint(x0, y0, x1, y1, out, material):
        if side == "front":
            house.box((x0, y0, EAVE - out), (x1, y1, EAVE + 1), material)
        else:
            edge = EAVE if side == "left" else house.size[0] - EAVE - 1
            low, high_ = (edge - out, edge + 1) if side == "left" else (edge, edge + 1 + out)
            house.box((low, y0, x0), (high_, y1, x1), material)

    assert size_z > 2 * EAVE
    paint(left - 1, bottom - 1, left + wide + 1, bottom + high + 1, 1, "leather_strap")
    paint(left, bottom, left + wide, bottom + high, 1, glass)
    paint(left + wide // 2, bottom, left + wide // 2 + 1, bottom + high, 1, "leather_strap")
    paint(left - 1, bottom - 1, left + wide + 1, bottom, 2, "snow")


def house(wide, deep, high, walls="painted_boards", trim="wood", windows=(), door=None, chimney=None, corners=True):
    """A gabled house, ridge along X. The size is the walls'. windows are (side, left, bottom, wide, high, lit)."""
    rise = deep // 2 + EAVE
    slope = rise // 2 + 1
    model = PictureVolume(wide + 2 * EAVE, high + slope + 16, deep + 2 * EAVE)
    left, right, front, back = EAVE, EAVE + wide, EAVE, EAVE + deep
    model.box((left, 0, front), (right, high, back), walls)
    # Board lines every five voxels, one voxel deep, so the walls have a grain.
    for x in range(left + 4, right - 1, 5):
        if walls != "brick":
            model.box((x, 3, front), (x + 1, high, front + 1), "leather_strap")
    model.box((left, 0, front), (right, 3, back), "stone_dark")
    if corners:
        for x in (left, right - 2):
            for z in (front, back - 2):
                model.box((x, 0, z), (x + 2, high, z + 2), trim)
    middle = front + deep // 2
    for step in range(rise):
        up = high - 2 + step // 2
        for z in (middle - rise + step, middle + rise - 1 - step):
            inside = (left, right)
            model.box((inside[0], min(high, up), z), (inside[1], up + 1, z + 1), walls) if front <= z < back else None
            model.box((0, up, z), (model.size[0], up + 2, z + 1), "roof_slate")
            # Snow lies back from the eaves and from the ends,
            if step > 1:
                # and its steps wander, so they read as drifts and not as stripes.
                for x in range(1, model.size[0] - 1):
                    wander = _DRIFT[x * 2 // 3 % len(_DRIFT)]
                    model.box((x, up + 2, z), (x + 1, high + 1 + (step + wander) // 2, z + 1), "snow")
        model.box((left, high, middle - rise + step + 1), (right, max(high, up) + 1, middle + rise - 1 - step), walls)
    for side, *window in windows:
        _window(model, window[0] + EAVE, *window[1:], side=side)
    if door:
        x, material = door
        x += left
        model.box((x - 1, 0, front - 1), (x + 10, 22, front + 1), trim)
        model.box((x, 1, front - 1), (x + 9, 21, front + 1), material)
        model.box((x + 7, 10, front - 2), (x + 8, 12, front - 1), "brass")
        model.box((x - 2, 0, front - 3), (x + 11, 1, front), "stone_dark")
    if chimney:
        x, z, size, top = chimney
        model.box((left + x, high, front + z), (left + x + size, min(top, model.size[1]), front + z + size), "brick")
    return model.trimmed()


def booth():
    """The station booth: a wide lit window on the track side and a pale stripe under the eaves."""
    model = house(
        46, 30, 25, "painted_boards", windows=(("front", 5, 9, 24, 12, True), ("left", 8, 10, 12, 10, True), ("right", 8, 10, 12, 10, True)),
        door=(34, "enamel_signal_red"), chimney=(34, 18, 6, 50),
    )
    # The counter lip under the window.
    model.box((7, 7, 0), (33, 9, 3), "wood")
    return model


def bunkhouse():
    return house(
        78, 42, 24, "wood", trim="leather_strap", door=(35, "painted_wood_blue"), chimney=(60, 24, 7, 58),
        windows=(("front", 7, 9, 9, 10, True), ("front", 21, 9, 9, 10, False), ("front", 51, 9, 9, 10, True), ("front", 64, 9, 9, 10, True), ("right", 15, 9, 10, 10, True)),
    )


def kitchen():
    return house(
        50, 36, 23, "lining_linen", door=(6, "leather_pine"), chimney=(34, 20, 8, 56),
        windows=(("front", 22, 9, 10, 10, True), ("front", 37, 9, 8, 10, True), ("left", 12, 9, 10, 10, True)),
    )


def cells():
    model = house(30, 28, 20, "stone_dark", trim="steel", door=(4, "steel"), windows=(("front", 18, 10, 8, 7, False),))
    for x in range(21, 29, 2):
        model.box((x, 9, 0), (x + 1, 17, 3), "steel")
    return model


def boiler_house():
    """Brick, with a tall stack and an open fire door."""
    base = house(52, 40, 26, "brick", trim="stone_dark", windows=(("front", 36, 12, 10, 9, True), ("left", 12, 11, 12, 9, True)), corners=True)
    model = PictureVolume(base.size[0], 96, base.size[2])
    for x, y, z, material in base.solid():
        model.set_id(x, y, z, material)
    front = EAVE
    model.box((12, 0, front - 2), (28, 18, front + 2), "stone_dark")
    model.box((14, 3, front - 2), (26, 15, front + 1), None)
    model.box((14, 3, front + 1), (26, 15, front + 2), "lamp_glass")
    for x in (17, 22):
        model.box((x, 3, front - 1), (x + 1, 15, front), "stone_dark")
    for low, high, wide in ((20, 60, 12), (60, 88, 10), (88, 92, 12)):
        cylinder(model, 42 - wide // 2, 28 - wide // 2, wide, low, high, "brick")
    cylinder(model, 36, 22, 12, 92, 93, "snow")
    cylinder(model, 39, 25, 6, 88, 94, "coal")
    cylinder(model, 36, 22, 12, 58, 60, "stone_dark")
    return model.trimmed()


def water_tower():
    tower = PictureVolume(34, 76, 34)
    for x in (5, 26):
        for z in (5, 26):
            tower.box((x, 0, z), (x + 3, 40, z + 3), "wood")
    for y in (12, 26):
        tower.box((5, y, 5), (29, y + 2, 7), "leather_strap")
        tower.box((5, y, 27), (29, y + 2, 29), "leather_strap")
        tower.box((5, y, 5), (7, y + 2, 29), "leather_strap")
        tower.box((27, y, 5), (29, y + 2, 29), "leather_strap")
    tower.box((2, 40, 2), (32, 42, 32), "leather_strap")
    cylinder(tower, 3, 3, 28, 42, 62, "wood")
    for y in (45, 52, 59):
        cylinder(tower, 2, 2, 30, y, y + 1, "steel")
    for step in range(6):
        cylinder(tower, 1 + step * 2, 1 + step * 2, 32 - step * 4, 62 + step * 2, 64 + step * 2, "snow" if step else "roof_slate")
    tower.box((15, 30, 0), (18, 40, 3), "steel")
    return tower.trimmed()


def lamp_post(lit=True):
    post = PictureVolume(8, 34, 8)
    post.box((3, 0, 3), (5, 26, 5), "stone_dark")
    post.box((2, 0, 2), (6, 2, 6), "stone_dark")
    post.box((1, 25, 1), (7, 26, 7), "stone_dark")
    post.box((2, 26, 2), (6, 31, 6), "lamp_glass" if lit else "window_dark")
    post.box((1, 31, 1), (7, 32, 7), "stone_dark")
    post.box((2, 32, 2), (6, 33, 6), "snow")
    return post.trimmed()


def fence(gap=False):
    """Two metres of fence. A gap has a rail down."""
    part = PictureVolume(20, 14, 5)
    part.box((0, 0, 1), (2, 13, 3), "leather_strap")
    part.box((0, 13, 1), (2, 14, 3), "snow")
    if gap:
        for x in range(2, 20):
            y = max(0, 8 - x // 2)
            part.box((x, y, 1), (x + 1, y + 2, 2), "wood")
        return part
    for y in (4, 9):
        part.box((2, y, 1), (20, y + 2, 2), "wood")
    part.box((2, 11, 1), (20, 12, 2), "snow")
    for x in (7, 13):
        part.box((x, 0, 1), (x + 1, 12, 3), "wood")
    return part


def pine(high, wide):
    """Stepped skirts of needles, each with snow on it."""
    tree = PictureVolume(wide, high, wide)
    tree.box((wide // 2 - 1, 0, wide // 2 - 1), (wide // 2 + 2, high - 6, wide // 2 + 2), "leather_strap")
    skirts = 4
    for skirt in range(skirts):
        bottom = high // 7 + skirt * (high * 6 // 7) // skirts
        tall = (high - bottom) if skirt == skirts - 1 else (high * 6 // 7) // skirts + 2
        broad = wide - skirt * (wide - 8) // skirts
        for y in range(tall):
            here = max(1, broad - y * broad * 2 // (3 * tall))
            here -= (here - wide) % 2
            corner = (wide - here) // 2
            snowy = y >= tall * 3 // 5
            cylinder(tree, corner, corner, max(1, here), bottom + y, min(high, bottom + y + 1), "snow" if snowy and skirt else "pine_needles")
    return tree.trimmed()


def coal_heap():
    heap = PictureVolume(26, 9, 20)
    for y in range(8):
        for x in range(26):
            for z in range(20):
                if (x - 12) ** 2 * 100 // 169 + (z - 10) ** 2 <= (10 - y - (x * 7 + z * 5) % 3) ** 2:
                    heap.set(x, y, z, "coal")
    return heap.trimmed()


def wood_stack():
    stack = PictureVolume(24, 12, 9)
    for row in range(3):
        for log in range(6 - row % 2):
            x = log * 4 + (row % 2) * 2
            stack.box((x, row * 3, 0), (x + 3, row * 3 + 3, 9), "leather_strap")
            stack.box((x + 1, row * 3 + 1, 0), (x + 2, row * 3 + 2, 1), "bread_crust")
    stack.box((0, 9, 1), (23, 11, 9), "snow")
    return stack.trimmed()


def smoke(start, count):
    """Chimney smoke leaning to the right: small balls that grow, spread and overlap. It starts at low X."""
    cloud = PictureVolume(100, 90, 60)
    x, y = start, start // 2 + 1
    for i in range(count):
        wide = start + i // 2 + i * 5 % 4
        spread = i // 4 + 1
        middle = (x + i * 7 % (2 * spread + 1) - spread, y + i * 3 % (spread + 1), 30 + i * 11 % (2 * spread + 1) - spread)
        reach = wide // 2 + 1
        for at in np.ndindex(2 * reach + 1, 2 * reach + 1, 2 * reach + 1):
            spot = [middle[a] + at[a] - reach for a in range(3)]
            if 4 * sum((at[a] - reach) ** 2 for a in range(3)) <= wide * wide and all(0 <= spot[a] < cloud.size[a] for a in range(3)):
                cloud.set(*spot, "smoke")
        x, y = x + 1 + i // 5, y + 2 + i % 2
    return cloud.trimmed()


def lantern():
    """A hand lantern in 2.5 cm voxels."""
    light = PictureVolume(8, 15, 8)
    light.box((1, 0, 1), (7, 1, 7), "stone_dark")
    light.box((2, 1, 2), (6, 8, 6), "lamp_glass")
    light.box((1, 8, 1), (7, 10, 7), "stone_dark")
    light.box((2, 10, 3), (3, 14, 5), "stone_dark")
    light.box((5, 10, 3), (6, 14, 5), "stone_dark")
    light.box((2, 14, 3), (6, 15, 5), "stone_dark")
    return light


def crates():
    """Freight waiting on the platform."""
    pile = PictureVolume(30, 18, 14)
    for (x, y, z), (wide, high, deep), material in (
        ((0, 0, 1), (11, 9, 11), "wood"), ((12, 0, 0), (13, 10, 12), "leather_strap"), ((3, 9, 2), (9, 7, 9), "bread_crust"), ((26, 0, 5), (4, 5, 6), "leather_oxblood"),
    ):
        pile.box((x, y, z), (x + wide, y + high, z + deep), material)
        if wide > 5:
            for low in (y, y + high - 1):
                pile.box((x, low, z), (x + wide, low + 1, z + 1), "leather_strap" if material != "leather_strap" else "wood")
            pile.box((x + 1, y + high, z + 1), (x + wide - 1, y + high + 1, z + deep - 1), "snow")
    return pile.trimmed()


def bench():
    seat = PictureVolume(24, 9, 7)
    for x in (2, 20):
        seat.box((x, 0, 1), (x + 2, 4, 6), "stone_dark")
    seat.box((0, 4, 0), (24, 5, 6), "wood")
    seat.box((0, 6, 6), (24, 9, 7), "wood")
    seat.box((2, 5, 6), (4, 9, 7), "stone_dark")
    seat.box((20, 5, 6), (22, 9, 7), "stone_dark")
    seat.box((9, 5, 1), (22, 6, 5), "snow")
    return seat


def signal():
    """A track signal with its arm level and a small red lamp."""
    mast = PictureVolume(22, 56, 6)
    mast.box((14, 0, 2), (17, 54, 5), "stone_dark")
    mast.box((12, 0, 0), (19, 3, 6), "stone_dark")
    mast.box((0, 46, 1), (15, 50, 2), "enamel_signal_red")
    mast.box((3, 46, 1), (5, 50, 2), "paper")
    mast.box((17, 45, 1), (21, 50, 5), "stone_dark")
    mast.box((18, 46, 0), (20, 48, 1), "signal_lamp")
    mast.box((13, 54, 1), (18, 55, 6), "snow")
    return mast


def rail_trolley():
    """A hand-pumped trolley, parked for the night."""
    cart = PictureVolume(34, 20, 18)
    for x in (4, 24):
        for z in (0, 15):
            disc(cart, x, 0, 6, z, z + 3, "steel")
    cart.box((0, 5, 1), (34, 7, 17), "wood")
    cart.box((0, 7, 1), (10, 8, 17), "snow")
    cart.box((15, 7, 7), (19, 14, 11), "stone_dark")
    cart.box((6, 14, 8), (28, 16, 10), "enamel_signal_red")
    for x in (6, 26):
        cart.box((x, 14, 4), (x + 2, 16, 14), "steel")
    return cart



def snowman():
    """Someone had an afternoon off."""
    figure = PictureVolume(14, 22, 14)
    for wide, bottom in ((14, 0), (10, 8), (8, 14)):
        inset = (14 - wide) // 2
        for y in range(wide * 3 // 4):
            shrink = 1 if y in (0, wide * 3 // 4 - 1) else 0
            cylinder(figure, inset + shrink, inset + shrink, wide - 2 * shrink, bottom + y, min(22, bottom + y + 1), "snow")
    figure.box((3, 13, 3), (11, 15, 11), "enamel_signal_red")
    figure.box((8, 10, 2), (10, 13, 4), "enamel_signal_red")
    figure.box((6, 17, 1), (8, 18, 4), "preserved_fruit")
    for x in (4, 9):
        figure.box((x, 18, 2), (x + 1, 19, 4), "coal")
    figure.box((3, 20, 3), (11, 21, 11), "stone_dark")
    figure.box((4, 21, 4), (10, 22, 10), "stone_dark")
    return figure

"""The Kiosk trolley: a plank deck for the wares, a rail to hang timetables from, a push handle.

The deck top is DECK voxels up and the hooks hang from the rail at HOOK. The wheels are parts of
the rig and turn as it rolls in.
"""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

WIDTH, DEPTH = 208, 80
# The deck runs between these two, leaving room on the right for the handle.
LEFT, RIGHT = 4, 192
DECK = 32
# The underside of the hooks, where a timetable's loop sits.
HOOK = 101
HOOKS = (40, 92)


def build():
    cart = Volume(WIDTH, 118, DEPTH)
    # The deck: planks with a lip at the back and sides, and a brass edge facing the player.
    cart.box((LEFT, DECK - 5, 4), (RIGHT, DECK, DEPTH - 4), "wood")
    for z in (22, 40, 58):
        cart.box((LEFT, DECK - 1, z), (RIGHT, DECK, z + 1), "boot_leather")
    cart.box((LEFT, DECK, DEPTH - 7), (RIGHT, DECK + 5, DEPTH - 4), "leather_strap")
    for x in (LEFT, RIGHT - 3):
        cart.box((x, DECK, 24), (x + 3, DECK + 3, DEPTH - 4), "leather_strap")
    cart.box((LEFT, DECK - 4, 3), (RIGHT, DECK - 2, 4), "brass")
    # The chassis, and a painted skirt board in the Kiosk's own colour.
    cart.box((LEFT + 4, 16, 10), (RIGHT - 4, DECK - 5, DEPTH - 10), "leather_strap")
    cart.box((LEFT + 8, 17, 9), (RIGHT - 8, DECK - 7, 10), "velvet_plum")
    for x in range(LEFT + 14, RIGHT - 12, 16):
        cart.box((x, 20, 8), (x + 4, 24, 9), "brass")
    # Axle blocks over the four wheels.
    for x in (24, 160):
        cart.box((x, 9, 10), (x + 6, 16, DEPTH - 10), "stone_dark")
    # Two posts and the rail.
    for x in (LEFT + 2, 138):
        cart.box((x, DECK, DEPTH - 12), (x + 5, 112, DEPTH - 7), "wood")
        cart.box((x - 1, 112, DEPTH - 13), (x + 6, 116, DEPTH - 6), "brass")
    cart.box((LEFT + 7, 106, DEPTH - 11), (138, 110, DEPTH - 8), "tarnished_brass")
    for x in HOOKS:
        cart.box((x - 1, HOOK, DEPTH - 12), (x + 1, 110, DEPTH - 11), "brass")
        cart.box((x - 1, HOOK, DEPTH - 14), (x + 1, HOOK + 2, DEPTH - 11), "brass")
    # The push handle, out to the right.
    for z in (14, DEPTH - 18):
        cart.box((RIGHT, DECK - 4, z), (RIGHT + 12, DECK - 1, z + 3), "tarnished_brass")
        cart.box((RIGHT + 9, DECK - 1, z), (RIGHT + 12, DECK + 16, z + 3), "tarnished_brass")
    cart.box((RIGHT + 8, DECK + 14, 14), (RIGHT + 13, DECK + 19, DEPTH - 15), "leather_oxblood")
    return cart

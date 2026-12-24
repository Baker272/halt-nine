"""A pointed hood, a flared cloak to the knees, a lidded basket."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    hood = Volume(20, 26, 20)
    # The hood wraps the head from behind and rises to a point.
    rounded(hood, (0, 0, 4), (20, 18, 20), "wool_rose", 4)
    hood.box((1, 12, 1), (19, 17, 6), "wool_rose")
    hood.box((3, 0, 4), (17, 13, 18), None)
    for step in range(8):
        hood.box((2 + step, 18 + step, 8 + step // 2), (18 - step, 19 + step, 19), "wool_rose")
    basket = Volume(18, 24, 18)
    cylinder(basket, 0, 0, 18, 0, 12, "wood")
    cylinder(basket, 0, 0, 18, 12, 14, "leather_strap")
    for y in (3, 7):
        cylinder(basket, 0, 0, 18, y, y + 1, "cotton_ochre")
    for x in (2, 14):
        basket.box((x, 14, 8), (x + 2, 20, 10), "leather_strap")
    basket.box((2, 20, 8), (16, 22, 10), "leather_strap")
    basket.box((7, 19, 7), (11, 24, 11), "skin_umber")

    def cloak(pelvis):
        pelvis.box((0, 10, 0), (pelvis.size[0], 16, pelvis.size[2]), "wool_rose")

    def flare():
        cape = Volume(34, 26, 19)
        for y in range(26):
            inset = y // 4
            cape.box((inset, y, inset // 2), (34 - inset, y + 1, 19 - inset // 2), "wool_rose")
        return cape

    made = figure(
        leg=(7, 22), torso=(22, 26, 15), hips=(26, 16, 17), arm=(6, 25), skin="skin_umber",
        trousers="leather_strap", boots="boot_leather", coat="wool_rose", cuff="velvet_plum",
        face=head(14, 14, "skin_umber"), hat=hood, hat_rest=(10, 13, 10), luggage=basket, grip=(9, 22, 9),
    )
    # The cloak's torso flares, so it replaces the plain one.
    made[1] = ("torso", flare(), "hips", (13, 16, 8), (17, 0, 9), made[1][5])
    made[2] = ("head", made[2][1], "torso", (17, 26, 9), made[2][4], made[2][5])
    made[4] = ("arm_left", made[4][1], "torso", (3, 22, 9), made[4][4], made[4][5])
    made[5] = ("arm_right", made[5][1], "torso", (31, 22, 9), made[5][4], made[5][5])
    return made

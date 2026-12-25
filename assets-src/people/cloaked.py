"""A flared cloak over the shoulders and a heavy skirt."""

from haltvox.figure import figure
from haltvox.volume import Volume


def parts(cloak="wool_rose", trim="velvet_plum", hair="leather_oxblood", legs="leather_strap", fringe="lining_linen"):
    def hem(pelvis):
        pelvis.box((0, 10, 0), (pelvis.size[0], 16, pelvis.size[2]), cloak)

    made = figure(
        leg=(7, 22), torso=(22, 26, 15), hips=(26, 16, 17), arm=(6, 25), skin="skin_umber", hair=hair,
        trousers=legs, boots="boot_leather", coat=cloak, cuff=trim, skirt=hem,
    )
    # The cloak's torso flares, so it replaces the plain one.
    cape = Volume(34, 26, 19)
    for y in range(26):
        inset = y // 4
        cape.box((inset, y, inset // 2), (34 - inset, y + 1, 19 - inset // 2), cloak)
    cape.box((16, 0, 0), (18, 26, 1), trim)
    # A scarf wound round the top of the cloak, with its end hanging.
    for x, y, z, _ in list(cape.solid()):
        if y >= 22:
            cape.set(x, y, z, trim)
    cape.box((10, 13, 0), (14, 23, 2), trim)
    cape.box((10, 13, 0), (14, 14, 2), fringe)
    made[1] = ("torso", cape, "hips", (13, 16, 8), (17, 0, 9), made[1][5])
    made[2] = ("head", made[2][1], "torso", (17, 26, 9), made[2][4], made[2][5])
    made[3] = ("arm_left", made[3][1], "torso", (3, 22, 9), made[3][4], made[3][5])
    made[4] = ("arm_right", made[4][1], "torso", (31, 22, 9), made[4][4], made[4][5])
    return made

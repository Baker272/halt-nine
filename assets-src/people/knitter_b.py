"""The knitter's second outfit: a buttoned plum cardigan and a short pale neckerchief."""

from haltvox.figure import figure


def parts():
    made = figure(
        leg=(8, 27), torso=(24, 23, 15), hips=(20, 8, 13), arm=(7, 25), skin="skin_sand", hair="boot_leather",
        trousers="wool_steel_blue", boots="leather_oxblood", coat="velvet_plum", cuff="wool_rose",
        shirt="lining_linen", button="bread_crumb",
    )
    chest = made[1][1]
    chest.box((0, 20, 0), (24, 23, 15), "bread_crumb")
    for step in range(4):
        chest.box((8 + step, 19 - step, 0), (16 - step, 20 - step, 1), "bread_crumb")
    # Two knitted welts along the hem.
    chest.box((0, 1, 0), (24, 2, 1), "wool_rose")
    chest.box((0, 3, 0), (24, 4, 1), "wool_rose")
    return made

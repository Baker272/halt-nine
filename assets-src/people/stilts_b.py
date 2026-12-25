"""The stilts' second outfit: a long green coat over a pale shirt, with a narrow scarf."""

from haltvox.figure import figure


def parts():
    def tails(pelvis):
        pelvis.box((6, 0, 0), (8, pelvis.size[1] - 3, 1), "leather_ink")

    made = figure(
        leg=(6, 42), torso=(14, 30, 11), hips=(14, 8, 11), arm=(5, 34), skin="skin_deep", hair="leather_strap",
        trousers="wool_steel_blue", boots="boot_leather", coat="leather_pine", cuff="bread_crumb", skirt=tails,
        shirt="bread_crumb", button="brass",
    )
    chest = made[1][1]
    chest.box((0, 26, 0), (14, 30, 11), "wool_rose")
    chest.box((8, 14, 0), (11, 26, 1), "wool_rose")
    chest.box((8, 14, 0), (11, 15, 1), "lining_linen")
    return made

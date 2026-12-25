"""The joiner's second outfit: a waistcoat over an ochre shirt and dark trousers."""

from haltvox.figure import figure


def parts():
    made = figure(
        leg=(9, 30), torso=(28, 26, 14), hips=(18, 11, 14), arm=(7, 29), skin="skin_deep", hair="stone_dark",
        trousers="leather_ink", boots="boot_leather", coat="cotton_ochre", cuff="lining_linen",
        shirt="bread_crumb",
    )
    chest = made[1][1]
    for x in (4, 17):
        chest.box((x, 0, 0), (x + 7, 20, 1), "leather_strap")
    chest.box((11, 0, 0), (17, 8, 1), "leather_strap")
    for y in (2, 6):
        chest.set(13, y, 0, "brass")
    return made

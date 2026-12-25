"""The porter's second outfit: a short jacket with two patch pockets and a knitted muffler."""

from haltvox.figure import figure


def parts():
    made = figure(
        leg=(8, 30), torso=(20, 28, 13), hips=(22, 15, 14), arm=(6, 30), skin="skin_umber", hair="leather_strap",
        trousers="leather_strap", boots="leather_oxblood", coat="wool_steel_blue", cuff="leather_ink",
        shirt="lining_linen", button="tin",
    )
    chest = made[1][1]
    chest.box((0, 24, 0), (20, 28, 13), "cotton_ochre")
    chest.box((4, 12, 0), (8, 24, 1), "cotton_ochre")
    for x in (3, 13):
        chest.box((x, 3, 0), (x + 4, 7, 1), "leather_ink")
    return made

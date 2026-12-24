"""Broad shoulders, a flat peaked cap, a leather apron and an open tool tray."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    cap = Volume(18, 6, 22)
    rounded(cap, (0, 0, 5), (18, 6, 21), "stone_dark", 3)
    cap.box((2, 0, 0), (16, 2, 6), "stone_dark")
    tools = Volume(12, 22, 30)
    tools.box((0, 0, 0), (12, 9, 30), "wood")
    tools.box((1, 2, 1), (11, 9, 29), None)
    tools.box((3, 2, 4), (6, 13, 7), "steel")
    tools.box((2, 2, 21), (10, 7, 26), "tin")
    for z in (1, 27):
        tools.box((5, 9, z), (7, 18, z + 2), "wood")
    tools.box((5, 16, 1), (7, 18, 29), "wood")
    tools.box((4, 15, 13), (8, 22, 17), "skin_deep")

    def apron(pelvis):
        pelvis.box((4, 0, 0), (pelvis.size[0] - 4, pelvis.size[1] - 3, 1), "boot_leather")

    made = figure(
        leg=(9, 27), torso=(28, 26, 14), hips=(18, 11, 14), arm=(7, 29), skin="skin_deep",
        trousers="wool_steel_blue", boots="leather_oxblood", coat="lining_linen", cuff="leather_strap",
        face=head(14, 13, "skin_deep"), hat=cap, hat_rest=(9, 1, 13), luggage=tools, grip=(6, 20, 15), skirt=apron,
    )
    chest = made[1][1]
    chest.box((7, 0, 0), (21, 18, 1), "boot_leather")
    for x in (8, 18):
        chest.box((x, 18, 0), (x + 2, 26, 1), "boot_leather")
    return made

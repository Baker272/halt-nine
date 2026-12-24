"""Broad shoulders over narrow hips, in a leather apron."""

from haltvox.figure import figure


def parts():
    def apron(pelvis):
        pelvis.box((4, 0, 0), (pelvis.size[0] - 4, pelvis.size[1] - 3, 1), "boot_leather")

    made = figure(
        leg=(9, 30), torso=(28, 26, 14), hips=(18, 11, 14), arm=(7, 29), skin="skin_deep", hair="bristle_horsehair",
        trousers="wool_steel_blue", boots="leather_oxblood", coat="lining_linen", cuff="leather_strap", skirt=apron,
        shirt="wool_steel_blue",
    )
    chest = made[1][1]
    chest.box((7, 0, 0), (21, 18, 1), "boot_leather")
    for x in (8, 18):
        chest.box((x, 18, 0), (x + 2, 26, 1), "boot_leather")
    return made

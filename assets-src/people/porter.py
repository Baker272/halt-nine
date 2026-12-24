"""Middling and upright in a long belted coat."""

from haltvox.figure import figure


def parts():
    def skirts(pelvis):
        pelvis.box((8, 11, 0), (12, 13, 1), "brass")
        pelvis.box((9, 0, 0), (11, 11, 1), "leather_strap")

    return figure(
        leg=(8, 30), torso=(20, 28, 13), hips=(22, 15, 14), arm=(6, 30), skin="skin_umber", hair="stone_dark",
        trousers="wool_steel_blue", boots="boot_leather", coat="leather_pine", cuff="lining_linen", skirt=skirts,
        shirt="bread_crumb", button="brass",
    )

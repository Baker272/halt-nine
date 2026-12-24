"""Short and very wide."""

from haltvox.figure import figure


def parts():
    return figure(
        leg=(10, 19), torso=(32, 24, 17), hips=(30, 9, 17), arm=(8, 26), skin="skin_sand", hair="leather_strap",
        trousers="leather_ink", boots="leather_strap", coat="cotton_ochre", cuff="bristle_horsehair",
        shirt="lining_linen", button="leather_strap",
    )

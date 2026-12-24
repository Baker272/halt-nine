"""Middling and round-shouldered, in a short jacket and a huge scarf."""

from haltvox.figure import figure


def parts():
    made = figure(
        leg=(8, 27), torso=(24, 23, 15), hips=(20, 8, 13), arm=(7, 25), skin="skin_sand", hair="cotton_ochre",
        trousers="book_cloth_verdigris", boots="leather_strap", coat="wool_steel_blue", cuff="lining_linen",
    )
    chest = made[1][1]
    chest.box((0, 17, 0), (24, 23, 15), "enamel_signal_red")
    chest.box((14, 3, 0), (20, 17, 2), "enamel_signal_red")
    chest.box((14, 3, 0), (20, 5, 2), "lining_linen")
    return made

"""The bundler's second outfit: a thick striped pullover and brown trousers."""

from haltvox.figure import figure


def parts():
    made = figure(
        leg=(10, 19), torso=(32, 24, 17), hips=(30, 9, 17), arm=(8, 26), skin="skin_sand", hair="stone_dark",
        trousers="boot_leather", boots="leather_ink", coat="leather_pine", cuff="bread_crumb",
    )
    chest = made[1][1]
    for y in (7, 13):
        for x, at, z, _ in list(chest.solid()):
            if at in (y, y + 1):
                chest.set(x, at, z, "bread_crumb")
    chest.box((11, 21, 0), (21, 24, 1), "bread_crumb")
    return made

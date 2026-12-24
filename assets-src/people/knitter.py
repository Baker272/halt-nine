"""Middling height, a bobble hat, a huge scarf, a doctor's style bag."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    bobble = Volume(20, 17, 17)
    rounded(bobble, (0, 0, 1), (20, 9, 16), "painted_wood_blue", 4)
    bobble.box((0, 0, 0), (20, 3, 17), "lining_linen")
    cylinder(bobble, 5, 4, 10, 9, 17, "lining_linen")
    bag = Volume(12, 22, 22)
    for y in range(14):
        inset = max(0, y - 8)
        bag.box((0, y, inset), (12, y + 1, 22 - inset), "leather_ink")
    bag.box((0, 13, 5), (12, 15, 17), "brass")
    bag.box((5, 15, 7), (7, 18, 15), "leather_strap")
    bag.box((4, 17, 9), (8, 22, 13), "skin_sand")
    face = head(14, 14, "skin_sand")
    made = figure(
        leg=(8, 24), torso=(22, 25, 14), hips=(22, 9, 14), arm=(6, 27), skin="skin_sand",
        trousers="book_cloth_verdigris", boots="leather_strap", coat="wool_steel_blue", cuff="lining_linen",
        face=face, hat=bobble, hat_rest=(10, 2, 8), luggage=bag, grip=(6, 20, 11),
    )
    scarf = made[1][1]
    scarf.box((0, 19, 0), (22, 25, 14), "enamel_signal_red")
    scarf.box((13, 6, 0), (19, 19, 2), "enamel_signal_red")
    scarf.box((13, 6, 0), (19, 8, 2), "lining_linen")
    return made

"""Tall, long coat, round brimmed hat, a strapped trunk."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    hat = Volume(22, 9, 22)
    cylinder(hat, 0, 0, 22, 0, 2, "leather_strap")
    cylinder(hat, 4, 4, 14, 2, 9, "leather_strap")
    cylinder(hat, 4, 4, 14, 2, 4, "enamel_signal_red")
    trunk = Volume(10, 24, 24)
    trunk.box((0, 0, 0), (10, 16, 24), "leather_oxblood")
    for z in (4, 18):
        trunk.box((0, 0, z), (10, 16, z + 2), "leather_strap")
    trunk.box((4, 16, 8), (6, 19, 16), "brass")
    trunk.box((3, 18, 10), (7, 24, 14), "skin_umber")

    def buttons(pelvis):
        pelvis.box((8, 7, 0), (12, 9, 1), "brass")

    return figure(
        leg=(8, 30), torso=(20, 28, 13), hips=(20, 10, 13), arm=(6, 30), skin="skin_umber",
        trousers="wool_steel_blue", boots="boot_leather", coat="leather_pine", cuff="lining_linen",
        face=head(14, 14, "skin_umber"), hat=hat, hat_rest=(11, 2, 11), luggage=trunk, grip=(5, 22, 12), skirt=buttons,
    )

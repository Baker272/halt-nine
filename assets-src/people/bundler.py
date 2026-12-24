"""Short and very wide, a fur cap with ear flaps, a knotted sack."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    cap = Volume(24, 16, 17)
    rounded(cap, (3, 7, 1), (21, 16, 16), "bristle_horsehair", 4)
    cap.box((2, 6, 0), (22, 10, 17), "bristle_horsehair")
    for x in (0, 21):
        cap.box((x, 0, 4), (x + 3, 9, 12), "bristle_horsehair")
    sack = Volume(20, 28, 20)
    rounded(sack, (0, 0, 0), (20, 18, 20), "lining_linen", 6)
    sack.box((6, 18, 6), (14, 21, 14), "leather_strap")
    sack.box((5, 21, 5), (15, 24, 15), "lining_linen")
    sack.box((8, 23, 8), (12, 28, 12), "skin_sand")
    return figure(
        leg=(10, 16), torso=(32, 24, 17), hips=(30, 9, 17), arm=(8, 26), skin="skin_sand",
        trousers="leather_ink", boots="leather_strap", coat="cotton_ochre", cuff="bristle_horsehair",
        face=head(16, 13, "skin_sand"), hat=cap, hat_rest=(12, 6, 7), luggage=sack, grip=(10, 26, 10),
    )

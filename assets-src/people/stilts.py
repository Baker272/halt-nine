"""Very tall and narrow, a stovepipe hat, a long flat portfolio."""

from haltvox.figure import block, figure, head
from haltvox.shapes import cylinder, rounded
from haltvox.volume import Volume


def parts():
    pipe = Volume(16, 20, 16)
    cylinder(pipe, 0, 0, 16, 0, 2, "stone_dark")
    cylinder(pipe, 2, 2, 12, 2, 20, "stone_dark")
    cylinder(pipe, 2, 2, 12, 3, 6, "velvet_plum")
    folio = Volume(5, 26, 34)
    folio.box((0, 0, 0), (5, 22, 34), "book_cloth_verdigris")
    folio.box((0, 16, 0), (5, 18, 34), "brass")
    folio.box((1, 22, 14), (4, 26, 20), "skin_deep")
    return figure(
        leg=(6, 42), torso=(14, 30, 11), hips=(14, 8, 11), arm=(5, 34), skin="skin_deep",
        trousers="leather_strap", boots="leather_ink", coat="velvet_plum", cuff="paper",
        face=head(12, 15, "skin_deep"), hat=pipe, hat_rest=(8, 1, 8), luggage=folio, grip=(2, 24, 17),
    )

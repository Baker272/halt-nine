"""A transit card: a green band, a line with its stops along the foot, one punched hole."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    card = papers.sheet("transit_card", "bread_crumb")
    card.box((0, 30, 0), (58, 36, 1), "book_cloth_verdigris")
    papers.writing(card, 4, 32, (24,), 1, "bread_crumb")
    papers.writing(card, 23, 13, (26, 22, 14, 14), 4, "steel")
    card.box((23, 4, 0), (37, 5, 1), "leather_ink")
    for x in (23, 29, 36):
        papers.disc(card, x - 1, 3, 3, "leather_ink")
    card.box((53, 32, 0), (56, 34, 2), None)
    papers.frames(card, "transit_card", "leather_strap")
    return card

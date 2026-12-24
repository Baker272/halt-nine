"""A passport lying open: two pages in an ink cover, photograph left, seal low right."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    page = papers.sheet("passport", "paper")
    for low, high in (((0, 0), (68, 2)), ((0, 44), (68, 46)), ((0, 0), (2, 46)), ((66, 0), (68, 46))):
        page.box((*low, 0), (*high, 2), "leather_ink")
    # The fold, and the stitches in it.
    page.box((33, 2, 0), (35, 44, 1), "lining_linen")
    for y in range(6, 42, 6):
        page.box((33, y, 0), (34, y + 3, 1), "steel")
    page.box((5, 38, 0), (26, 41, 1), "leather_ink")
    papers.writing(page, 6, 4, (19, 14), 4, "steel")
    papers.writing(page, 39, 25, (23, 18, 22, 12), 4, "wool_steel_blue")
    page.box((39, 39, 0), (60, 41, 1), "steel")
    papers.frames(page, "passport", "wool_steel_blue")
    return page

"""A work order on coarse paper: a heading, boxes to tick and the order itself."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    sheet = papers.sheet("work_order", "lining_linen")
    sheet.box((4, 58, 0), (30, 61, 1), "leather_ink")
    sheet.box((4, 56, 0), (44, 57, 1), "leather_ink")
    papers.writing(sheet, 5, 40, (20, 17, 21, 14), 4, "steel")
    for i, y in enumerate((31, 26, 21)):
        sheet.box((5, y, 0), (9, y + 4, 1), "steel")
        sheet.box((6, y + 1, 0), (8, y + 3, 1), "leather_ink" if i == 1 else "lining_linen")
        papers.writing(sheet, 11, y + 1, (28 - i * 4,), 1, "wool_steel_blue")
    papers.writing(sheet, 5, 8, (18, 16, 19), 4, "steel")
    # Two holes where it hung on a nail board.
    for x in (12, 34):
        sheet.box((x, 62, 0), (x + 2, 63, 2), None)
    papers.frames(sheet, "work_order", "leather_strap")
    return sheet

"""A freight waybill: a ruled table for what is carried and a little weighing sign."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    bill = papers.sheet("freight_waybill", "straw")
    bill.box((0, 40, 0), (74, 41, 1), "leather_ink")
    papers.writing(bill, 4, 42, (30,), 1, "leather_ink")
    for y in (4, 12, 20, 28, 36):
        bill.box((4, y, 0), (53, y + 1, 1), "leather_strap")
    for x in (4, 22, 52):
        bill.box((x, 4, 0), (x + 1, 37, 1), "leather_strap")
    for i, y in enumerate((32, 24, 16, 8)):
        papers.writing(bill, 7, y, (12 - i % 2 * 3,), 1, "steel")
        papers.writing(bill, 26, y, (22 - i * 3,), 1, "leather_ink")
    # A balance: beam, post and two pans.
    bill.box((60, 44, 0), (69, 45, 1), "leather_ink")
    bill.box((64, 41, 0), (65, 45, 1), "leather_ink")
    for x in (59, 68):
        bill.box((x, 42, 0), (x + 3, 43, 1), "leather_ink")
    papers.frames(bill, "freight_waybill", "leather_strap")
    return bill

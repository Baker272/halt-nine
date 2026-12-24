"""A medical slip: a torn top edge, a sprig of a herb as the pharmacy's sign and a few dosage lines."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    slip = papers.sheet("medical_slip", "paper")
    for x in range(42):
        if x % 4 < 2:
            slip.box((x, 53, 0), (x + 1, 54, 2), None)
    # The sprig: a stem with leaves in pairs.
    slip.box((33, 33, 0), (34, 48, 1), "book_cloth_verdigris")
    for y in (36, 40, 44):
        for step in (1, 2, 3):
            for x in (33 - step, 33 + step):
                slip.box((x, y + step - 1, 0), (x + 1, y + step + 1, 1), "book_cloth_verdigris")
    papers.writing(slip, 20, 32, (8,), 1, "steel")
    papers.writing(slip, 4, 21, (33, 30), 4, "steel")
    slip.box((4, 18, 0), (19, 19, 1), "wool_steel_blue")
    papers.writing(slip, 4, 6, (15, 12, 16), 4, "wool_steel_blue")
    papers.frames(slip, "medical_slip", "wool_steel_blue")
    return slip

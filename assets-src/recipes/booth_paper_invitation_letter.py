"""A letter of invitation on cream paper, with a ruled border, a greeting and a signature."""

from haltvox import papers

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def build():
    letter = papers.sheet("invitation_letter", "paper")
    for x in (2, 45):
        letter.box((x, 2, 0), (x + 1, 60, 1), "wool_rose")
    for y in (2, 59):
        letter.box((2, y, 0), (46, y + 1, 1), "wool_rose")
    papers.writing(letter, 24, 52, (18,), 1, "leather_ink")
    papers.writing(letter, 24, 36, (17, 19, 15, 18), 4, "steel")
    papers.writing(letter, 6, 24, (36, 33, 22), 4, "steel")
    # A signature, one unbroken wave.
    for i, lift in enumerate((0, 1, 2, 3, 2, 1, 0, 1, 2, 1, 0, 0, 1, 1, 2, 2, 1, 0)):
        letter.set(6 + i, 10 + lift, 0, "leather_ink")
    letter.box((6, 7, 0), (24, 8, 1), "lining_linen")
    papers.frames(letter, "invitation_letter", "wool_rose")
    return letter

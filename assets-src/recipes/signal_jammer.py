"""Class A. A pocket jammer: a black moulded case, two bare aerials and one red lamp."""

from haltvox.shapes import disc, rounded
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    box = Volume(26, 32, 5)
    rounded(box, (0, 0, 0), (26, 20, 5), "vulcanite", 2)
    for x in (4, 20):
        box.box((x, 20, 1), (x + 2, 31, 3), "vulcanite")
        box.box((x - 1, 30, 1), (x + 3, 32, 3), "brass")
    # Two tuning knobs and a slot for the strength needle.
    for x in (4, 10):
        disc(box, x, 4, 5, 0, 1, "brass")
    box.box((4, 12, 0), (15, 16, 1), "brass")
    box.box((10, 13, 0), (11, 15, 1), "steel")
    for y in (5, 8, 11):
        box.box((17, y, 0), (23, y + 1, 1), None)
    box.box((19, 15, 0), (22, 17, 1), "enamel_signal_red")
    return box.trimmed()

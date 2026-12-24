"""Class B. A forger's tray: sticks of sealing wax and two blank brass dies."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()


def build():
    kit = Volume(34, 24, 5)
    kit.box((0, 0, 4), (34, 24, 5), "wood")
    for x in (2, 8, 14):
        kit.box((x, 2, 0), (x + 5, 22, 4), "sealing_wax_jade")
    disc(kit, 22, 12, 10, 1, 4, "sealing_wax_jade")
    disc(kit, 25, 15, 4, 1, 2, "brass")
    disc(kit, 22, 1, 10, 1, 4, "sealing_wax_jade")
    disc(kit, 25, 4, 4, 1, 2, "brass")
    return kit.trimmed()

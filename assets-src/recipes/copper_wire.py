"""Class B. A flat coil of bare copper, tied twice, with one loose end."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

ACROSS = 30
TAIL = 4


def build():
    coil = Volume(ACROSS + TAIL, ACROSS, 3)
    for y in range(ACROSS):
        for x in range(ACROSS):
            reach = (2 * x + 1 - ACROSS) ** 2 + (2 * y + 1 - ACROSS) ** 2
            if not 13 ** 2 <= reach <= ACROSS ** 2:
                continue
            coil.box((x, y, 1), (x + 1, y + 1, 3), "copper_drawn")
            # Grooves between the turns on the face.
            if not (18 ** 2 < reach <= 20 ** 2 or 23 ** 2 < reach <= 25 ** 2):
                coil.set(x, y, 0, "copper_drawn")
    for low, high in (((12, 0, 0), (17, 9, 3)), ((12, ACROSS - 9, 0), (17, ACROSS, 3))):
        for x in range(low[0], high[0]):
            for y in range(low[1], high[1]):
                if coil.get(x, y, 1):
                    coil.box((x, y, 0), (x + 1, y + 1, 3), "lining_linen")
    coil.box((ACROSS - 3, 14, 1), (ACROSS + TAIL, 16, 2), "copper_drawn")
    coil.box((ACROSS + TAIL - 2, 16, 1), (ACROSS + TAIL, 19, 2), "copper_drawn")
    return coil.trimmed()

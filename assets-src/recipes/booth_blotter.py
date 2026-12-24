"""A felt mat with a stitched edge and leather corners, where bags are opened. It lies flat."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

WIDTH, DEPTH = 150, 96
CORNER = 16


def build():
    mat = Volume(WIDTH, 2, DEPTH)
    mat.box((0, 0, 0), (WIDTH, 1, DEPTH), "leather_strap")
    mat.box((2, 1, 2), (WIDTH - 2, 2, DEPTH - 2), "leather_pine")
    for x in range(8, WIDTH - 8, 5):
        for z in (5, DEPTH - 6):
            mat.box((x, 1, z), (x + 2, 2, z + 1), "leather_strap")
    for z in range(8, DEPTH - 8, 5):
        for x in (5, WIDTH - 6):
            mat.box((x, 1, z), (x + 1, 2, z + 2), "leather_strap")
    for right in (False, True):
        for back in (False, True):
            for a in range(CORNER):
                for b in range(CORNER - a):
                    x, z = (WIDTH - 1 - a if right else a), (DEPTH - 1 - b if back else b)
                    mat.set(x, 1, z, "leather_strap")
    return mat

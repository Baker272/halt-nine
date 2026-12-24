"""The snow on the platform outside, in 5 cm voxels, trodden flat where people have queued."""

from haltvox.volume import Volume

VOXEL_MM = 50
SPACES = ()
KIND = "prop"

WIDTH, DEPTH = 200, 120
# The path people walk along, from front to back.
PATH = (30, 70)


def _numbers(seed):
    """A small fixed sequence, so every machine walks the same way."""
    state = seed
    while True:
        state = (state * 1103515245 + 12345) % 2147483648
        yield state >> 16


def build():
    ground = Volume(WIDTH, 2, DEPTH)
    ground.box((0, 0, 0), (WIDTH, 1, DEPTH), "trodden_snow")
    ground.box((0, 1, 0), (WIDTH, 2, DEPTH), "snow")
    draw = _numbers(9)
    # Bootprints: each shows the pressed snow a layer down.
    for _ in range(520):
        x = next(draw) % (WIDTH - 5)
        z = PATH[0] + next(draw) % (PATH[1] - PATH[0])
        wide, long = (5, 3) if next(draw) % 2 else (3, 5)
        ground.box((x, 1, z), (x + wide, 2, z + long), None)
    # A few strays off the path.
    for _ in range(70):
        x, z = next(draw) % (WIDTH - 3), next(draw) % (DEPTH - 3)
        ground.box((x, 1, z), (x + 2, 2, z + 3), None)
    return ground

"""The slatted plate that sinks under a bag."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_scale"
HANGS = (
    ("platform", (36, 10, 21), (34, 0, 19), None),
)


def build():
    plate = Volume(68, 2, 38)
    plate.box((0, 0, 0), (68, 2, 38), "tin")
    for x in range(6, 66, 8):
        plate.box((x, 1, 0), (x + 2, 2, 38), None)
    return plate

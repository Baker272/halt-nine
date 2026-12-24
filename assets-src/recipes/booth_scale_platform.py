"""The slatted plate that sinks under a bag."""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: JOINT in the parent's voxels meets PIVOT in its own.
PARENT, JOINT, PIVOT = "booth_scale", (36, 10, 21), (34, 0, 19)


def build():
    plate = Volume(68, 2, 38)
    plate.box((0, 0, 0), (68, 2, 38), "tin")
    for x in range(6, 66, 8):
        plate.box((x, 1, 0), (x + 2, 2, 38), None)
    return plate

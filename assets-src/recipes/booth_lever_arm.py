"""The lever itself, which the player pulls."""

from haltvox.shapes import cylinder
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_lever"
HANGS = (
    ("arm", (14, 10, 24), (6, 0, 19), {"x": (-25, 25)}),
)


def build():
    arm = Volume(28, 64, 40)
    for step in range(38):
        z = 22 - step // 3
        arm.box((12, 10 + step, z), (16, 11 + step, z + 4), "tin")
    for y, wide in enumerate((6, 10, 12, 12, 12, 12, 10, 6)):
        cylinder(arm, 14 - wide // 2, 11 - wide // 2, wide, 48 + y * 2, 50 + y * 2, "enamel_signal_red")
    return arm.trimmed()

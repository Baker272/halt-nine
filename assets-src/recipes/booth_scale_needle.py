"""The dial needle."""

from haltvox.shapes import disc
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"
# Where it hangs: (name, joint in the parent, pivot in itself, turn limits in degrees).
PARENT = "booth_scale"
HANGS = (
    ("needle", (36, 56, 38), (3, 3, 1), {"z": (-300, 30)}),
)


def build():
    needle = Volume(8, 14, 2)
    for step in range(10):
        needle.box((2 + step // 2, 2 + step, 0), (4 + step // 2, 3 + step, 1), "enamel_signal_red")
    disc(needle, 0, 0, 6, 0, 2, "brass")
    return needle.trimmed()

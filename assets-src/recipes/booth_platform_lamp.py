"""A lamp on an iron post out on the platform, in 2.5 cm voxels."""

from haltvox.volume import Volume

VOXEL_MM = 25
SPACES = ()
KIND = "prop"


def build():
    post = Volume(20, 124, 20)
    post.box((5, 0, 5), (15, 4, 15), "stone_dark")
    post.box((7, 4, 7), (13, 10, 13), "stone_dark")
    post.box((8, 10, 8), (12, 104, 12), "stone_dark")
    post.box((7, 70, 7), (13, 73, 13), "stone_dark")
    post.box((4, 104, 4), (16, 107, 16), "stone_dark")
    post.box((5, 107, 5), (15, 120, 15), "lamp_glass")
    for x in (4, 15):
        for z in (4, 15):
            post.box((x, 104, z), (x + 1, 121, z + 1), "stone_dark")
    for step in range(3):
        post.box((2 + step * 2, 120 + step, 2 + step * 2), (18 - step * 2, 121 + step, 18 - step * 2), "stone_dark")
    post.box((6, 123, 6), (14, 124, 14), "snow")
    return post.trimmed()

"""Hats and marks on the face. The case picks them, and they sit on any passenger's head.

Both are drawn in head coordinates: the head fills 0 to 14, 0 to 14 and 0 to 13, the face looks toward
low Z, and the passenger's left is on the viewer's right (high X).
"""

from .figure import CROWN, head
from .volume import Volume

# Room around the head to draw in. Head point (0, 0, 0) is at this corner of the canvas.
_AT = (6, 2, 6)
_SIZE = (26, 28, 26)
# Hats may lean a little on the head.
HAT_TURNS = {"x": (-8, 8), "z": (-8, 8)}


class Canvas:
    def __init__(self):
        self.volume = Volume(*_SIZE)

    def box(self, low, high, material):
        self.volume.box(
            tuple(low[a] + _AT[a] for a in range(3)), tuple(high[a] + _AT[a] for a in range(3)), material
        )


def hat(canvas):
    """The finished hat: (volume, joint on the head, pivot in the hat). Nothing stays inside the head."""
    # Only the head itself is cut away, so a hat hugs the rounded crown with no gap.
    for x, y, z, _ in head("skin_sand", "stone_dark").solid():
        canvas.box((x, y, z), (x + 1, y + 1, z + 1), None)
    filled = list(canvas.volume.solid())
    low = [min(voxel[a] for voxel in filled) for a in range(3)]
    pivot = tuple(CROWN[a] + _AT[a] - low[a] for a in range(3))
    return canvas.volume.trimmed(), CROWN, pivot


def mark(cells):
    """A mark one voxel proud of the face: (volume, joint on the head, pivot in the mark)."""
    left, bottom = min(x for x, _ in cells), min(y for _, y in cells)
    volume = Volume(max(x for x, _ in cells) - left + 1, max(y for _, y in cells) - bottom + 1, 1)
    for x, y in cells:
        volume.set(x - left, y - bottom, 0, "scar_tissue")
    return volume, (left, bottom, 0), (0, 0, 1)

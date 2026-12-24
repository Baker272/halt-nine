"""The booth window, slid open: the right half is clear to speak through, and its sash stands
behind the left half. A wooden frame, one mullion, a pass-through slot and snow on the sill.
"""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"


def _sash(window):
    """The right sash, pushed across behind the left pane, a little out of line with the fixed bars."""
    for x in (14, 90):
        window.box((x, 16, 12), (x + 4, 144, 14), "leather_strap")
    for y in (20, 98, 138):
        window.box((14, y, 12), (94, y + 4, 14), "leather_strap")
    # A brass grip on its leading edge, to pull it shut again.
    window.box((91, 62, 11), (93, 78, 12), "brass")


def build():
    window = Volume(200, 156, 14)
    window.box((0, 0, 4), (200, 156, 14), "wood")
    window.box((12, 16, 4), (188, 144, 14), None)
    window.box((97, 16, 7), (103, 144, 12), "wood")
    window.box((12, 104, 7), (188, 109, 12), "wood")
    # The counter lip, proud of the frame, with the pass-through below the glass.
    window.box((0, 10, 0), (200, 16, 14), "wood")
    window.box((70, 0, 4), (130, 9, 14), None)
    window.box((68, 9, 3), (132, 11, 5), "brass")
    for x in (1, 185):
        for y in (1, 141):
            window.box((x, y, 3), (x + 14, y + 14, 4), "brass")
    for x in range(12, 188):
        depth = 2 + (3 if (x // 17) % 3 == 0 else 1 if (x // 11) % 2 else 0)
        window.box((x, 16, 4), (x + 1, 16 + depth, 8), "snow")
    _sash(window)
    # The right half is open: no bar and no snow where faces show.
    window.box((103, 17, 5), (188, 146, 12), None)
    return window.trimmed()

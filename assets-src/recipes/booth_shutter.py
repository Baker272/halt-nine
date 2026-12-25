"""The window shutter for Dusk: two guide channels and the housing its slats roll up into.

The rig hangs ten slats and a foot in the guides and rests closed. To open it, move every slat and
the foot up to RAISED, where the housing hides them. Put the rig's low corner 6 voxels right and
16 up from the low corner of booth_window, in front of its frame.
"""

from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()
KIND = "prop"

WIDTH, DEPTH = 188, 8
# The top of the window's opening, and the height the moving parts wait at when the shutter is open.
TOP, RAISED = 128, 130


def build():
    frame = Volume(WIDTH, TOP + 20, DEPTH)
    for low, slot in ((0, 3), (WIDTH - 6, WIDTH - 6)):
        frame.box((low, 0, 1), (low + 6, TOP, 7), "stone_dark")
        frame.box((slot, 0, 2), (slot + 3, TOP, 6), None)
        for y in range(6, TOP, 24):
            frame.box((low + (1 if low == 0 else 3), y, 0), (low + (3 if low == 0 else 5), y + 2, 1), "brass")
    # The housing: a hollow box with a slot underneath for the slats.
    frame.box((0, TOP, 0), (WIDTH, TOP + 20, DEPTH), "wood")
    frame.box((2, TOP + 1, 1), (WIDTH - 2, TOP + 16, 7), None)
    frame.box((3, TOP, 2), (WIDTH - 3, TOP + 1, 6), None)
    frame.box((0, TOP, 0), (WIDTH, TOP + 2, 1), "brass")
    frame.box((0, TOP + 18, 0), (WIDTH, TOP + 20, 1), "leather_strap")
    for x in (4, WIDTH - 8):
        frame.box((x, TOP + 7, 0), (x + 4, TOP + 11, 1), "brass")
    return frame

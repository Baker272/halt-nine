"""The booth as plain data: which model stands where. The places come from layout.py.

Same axes and metres as the game: X right, Y up, Z away, with the origin on the desk top.
Nothing here needs Blender.
"""

from dataclasses import dataclass

import numpy as np

from haltvox.volume import Volume
from hero import real

from . import layout

MM = 5
WALL_FRONT, DESK_FRONT = layout.WALL_FRONT, layout.DESK_FRONT
BAG, LAMP, BOARD, WINDOW = layout.BAG, layout.LAMP, layout.BOARD, layout.WINDOW


@dataclass(frozen=True)
class Thing:
    """A model with its low corner at a place, never turned."""

    name: str
    ids: np.ndarray
    voxel_mm: float
    corner: tuple
    # Closed boxes hold air that no light reaches. A probe in there is as useless as one in the wood.
    closed: bool = False


def as_array(volume):
    """The volume's ids as an array indexed [x, y, z]."""
    size_x, size_y, size_z = volume.size
    return np.frombuffer(bytes(volume._voxels), np.uint8).reshape(size_z, size_y, size_x).transpose(2, 1, 0)


def _corner(name, volume, corner, voxel_mm=MM, closed=False):
    return Thing(name, as_array(volume), voxel_mm, tuple(float(c) for c in corner), closed)


def stood(name, volume, place, voxel_mm=MM, closed=False):
    """A model whose lower side has its middle at the place, like Shelf.Stand."""
    step = voxel_mm / 1000
    return _corner(name, volume, (place[0] - volume.size[0] / 2 * step, place[1], place[2] - volume.size[2] / 2 * step), voxel_mm, closed)


def _prop(place, root, *children, closed=False):
    """A rig at rest with its root's low corner at the place, like Shelf.PutRig."""
    step = MM / 1000
    for name, volume, parent, joint, pivot, _ in real.prop(root, *children):
        corner = place
        if parent:
            corner = tuple(place[axis] + (joint[axis] - pivot[axis]) * step for axis in range(3))
        yield _corner(f"{root}.{name}", volume, corner, closed=closed and not parent)


def _wall(left, bottom, width, height):
    wall = Volume(width, height, 3)
    first = round((left + 10) * 100)
    for x in range(width):
        wall.box((x, 0, 1 if (first + x) % 14 == 0 else 0), (x + 1, height, 3), "painted_pine")
    return _corner("wall", wall, (left, bottom, WALL_FRONT), 10)


def _boards():
    boards = Volume(200, 80, 2)
    boards.box((0, 0, 0), boards.size, "leather_strap")
    for x in range(0, 200, 11):
        boards.box((x, 0, 0), (x + 1, 80, 1), None)
    return _corner("boards", boards, (-1.85, -1.62, DESK_FRONT + 0.06), 20)


def _flap():
    """An empty flap as BoardWall.cs draws it."""
    flap = Volume(32, 42, 5)
    flap.box((0, 0, 1), flap.size, "stone_dark")
    flap.box((0, 20, 1), (32, 21, 2), None)
    return flap


def still():
    """Everything that never moves during a day. Only this may leave a shadow in the baked light."""
    yield _wall(-2.4, -0.3, 144, 250)
    yield _wall(-0.04, -0.3, 274, 250)
    yield _wall(-0.96, 0.82, 92, 138)
    yield _wall(-0.96, -0.3, 92, 39)
    for i, part in enumerate(("left", "middle", "right")):
        volume = real.model(f"booth_desk_{part}")
        step = MM / 1000
        yield _corner(f"desk_{part}", volume, (layout.DESK_MIDDLE + (i - 1) * 1.2 - volume.size[0] / 2 * step, -volume.size[1] * step, DESK_FRONT), closed=True)
        counter = real.model("booth_counter")
        yield _corner("counter", counter, (layout.DESK_MIDDLE + (i - 1) * 1.2 - counter.size[0] / 2 * step, -counter.size[1] * step, layout.COUNTER_BACK - counter.size[2] * step), closed=True)
    yield _boards()
    yield stood("blotter", real.model("booth_blotter"), tuple(BAG[axis] + layout.BLOTTER[axis] for axis in range(3)))
    for i in range(-2, 3):
        yield stood("rail", real.model("booth_rail"), (0.1 + i * 1.2, 1.5, 0.32))
    yield stood("window", real.model("booth_window"), WINDOW)
    yield from _prop(layout.CLOCK, "booth_clock", "booth_clock_hour", "booth_clock_minute")
    yield from _prop(LAMP, "booth_lamp", "booth_lamp_shade")
    yield stood("tray", real.model("booth_tray"), layout.TRAY)
    yield from _prop(layout.CABINET, "booth_xray_cabinet", "booth_xray_dial", closed=True)
    yield from _prop(layout.LEVER, "booth_lever")
    yield _corner("board", real.model("booth_board_frame"), BOARD)
    frame, flap = real.recipe("booth_board_frame"), _flap()
    for cell in range(15):
        column, row = cell % 5, cell // 5
        corner = (frame.FIRST[0] + column * frame.STEP[0], frame.FIRST[1] + row * frame.STEP[1], 3)
        yield _corner("flap", flap, tuple(BOARD[axis] + corner[axis] * MM / 1000 for axis in range(3)))
    for i, verdict in enumerate(("pass", "refuse", "detain", "settle", "seal")):
        yield stood(f"pad_{verdict}", real.model(f"booth_pad_{verdict}"), layout.stamp(i))


def loose(bag="suitcase_oxblood"):
    """What moves or changes. It shows up in pictures and tests, never in the bake."""
    yield stood("bag", real.model(bag), BAG)
    yield from _prop(layout.SCALE, "booth_scale", "booth_scale_needle", "booth_scale_platform")
    yield from _prop(layout.LEVER, "booth_lever", "booth_lever_arm")
    for i, verdict in enumerate(("pass", "refuse", "detain", "settle", "seal")):
        yield stood(f"stamp_{verdict}", real.model(f"booth_stamp_{verdict}"), (layout.stamp(i)[0], 0.025, layout.stamp(i)[2]))

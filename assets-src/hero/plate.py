"""Frame 2: an X-ray plate glowing with something wrong inside the lining.

The picture on the glass is the sum the game makes (Halt.Core.Voxels.XRayPlate): density added up from
front to back through one packed volume. Only the colours are chosen here.
"""

import math

import numpy as np
from mathutils import Matrix, Vector

from haltvox.volume import load_materials

from . import real
from .models import booth_room as room
from .stage import as_array, linear

SAMPLES = 64
GRADE = {"exposure": 0.5, "bloom": 0.05}
MM = room.VOXEL_MM

# Summed density and its colour. Clothes and leather stay dim, and solid metal burns.
RAMP = (
    (0, "#050B10"), (130, "#10272E"), (260, "#21474F"), (480, "#4F868A"), (700, "#AED2CF"), (840, "#DDF3F0"),
    (900, "#F0A020"), (1100, "#F0A020"), (3000, "#F6BC50"),
)


def packed():
    """The suitcase as a passenger packed it: (name, corner, quarter turn) in the case's own voxels."""
    recipe = real.recipe("suitcase_oxblood")
    case = as_array(real.model("suitcase_oxblood")).copy()
    rooms = {name: (low, high) for name, _, low, high in recipe.SPACES}
    things = (
        ("main", "folded_shirt", (0, 1, 1), 1), ("main", "book", (2, 3, 11), 0), ("main", "loaf", (45, 0, 2), 0), ("main", "mittens", (59, 20, 6), 0),
        # The one thing that is not on the list, flat between the leather and the lining.
        ("double_front", "service_pistol", (27, 19, 0), 0),
    )
    for space, name, offset, turn in things:
        low, high = rooms[space]
        item = as_array(real.model(name))
        if turn:
            item = np.rot90(item, turn, (0, 1))
        start = [low[a] + offset[a] for a in range(3)]
        end = [start[a] + item.shape[a] for a in range(3)]
        if any(end[a] > high[a] for a in range(3)):
            raise ValueError(f"{name} sticks out of {space}: {start} to {end}, room {low} to {high}")
        hole = case[start[0] : end[0], start[1] : end[1], start[2] : end[2]]
        if (hole.astype(bool) & item.astype(bool)).any():
            raise ValueError(f"{name} runs into something")
        hole[item > 0] = item[item > 0]
    return case


def plate(case):
    """The coloured X-ray, one pixel a voxel, top row first."""
    density = np.zeros(256, np.int64)
    for entry in load_materials().values():
        density[entry["id"]] = entry["density"]
    totals = density[case].sum(2).T[::-1]
    stops = [low for low, _ in RAMP]
    colours = np.array([linear(colour)[:3] for _, colour in RAMP])
    picture = np.ones((*totals.shape, 4), np.float32)
    for channel in range(3):
        picture[:, :, channel] = np.interp(totals, stops, colours[:, channel])
    return picture


def build(stage, size):
    _desk(stage, size)
    _cabinet(stage)
    stage.sky("#3C5468", 0.10)
    stage.light("AREA", 16, "#86A4BA", (-1.5, -1.5, 1.4), (0, 0, 0.25), 1.2)
    stage.light("AREA", 7, "#FFCB8A", (0.9, -1.3, 1.1), (0.1, 0, 0.3), 0.5)
    if size == "inner":
        stage.camera((-0.24, -1.42, 0.52), (0.035, 0, 0.25), 58, focus=(-0.04, -0.03, 0.30), aperture=4)
    else:
        stage.camera((-0.12, -2.88, 1.30), (-0.01, -0.05, 0.175), 56, focus=(-0.04, -0.03, 0.30), aperture=4)


def _cabinet(stage):
    cabinet = real.prop("booth_xray_cabinet", "booth_xray_dial")
    stage.rig(cabinet, MM, (0, 0.1, 0), pose={"dial_upper": {"z": -40}, "dial_lower": {"z": 65}})
    # The glass in the cabinet, 96 by 74 voxels. The case is 96 by 68 and stands on its lower edge.
    left, bottom, wide, high = 10, 24, 96, 74
    picture = plate(packed())
    screen = np.empty((high, wide, 4), np.float32)
    screen[:] = (*linear(RAMP[0][1])[:3], 1)
    top = (high - picture.shape[0]) // 2
    screen[top : top + picture.shape[0]] = picture
    step = MM / 1000
    size = real.model("booth_xray_cabinet").size
    front = 0.1 - size[2] * step / 2
    middle = ((left + wide / 2 - size[0] / 2) * step, front + 11 * step - 0.003, (bottom + high / 2) * step)
    stage.card("plate", screen, Matrix.Translation(middle), wide * step, high * step, glow=1.15, smooth=False, solid=True)


    # What the plate throws on the desk in front of it.
    stage.light("AREA", 1.0, "#6FD0D6", (middle[0], front - 0.02, middle[2]), (middle[0], front - 0.5, 0), 0.4, 0.3)


def _desk(stage, size):
    stage.place(room.wall(700, 360), MM, (0, 0.42, -0.1))
    counter = real.model("booth_counter")
    for row in range(9):
        for side in (-1, 0, 1):
            stage.place(counter, MM, (side * 1.2 + 0.2, 0.30 - row * 0.24, -0.28))
    stage.place(room.blotter(), MM, (0.0, -0.36 if size == "inner" else -0.42, 0))
    if size == "inner":
        stamps = ((0.20, -0.37, "detain", -16), (0.36, -0.31, "seal", 9))
    else:
        stamps = tuple((-0.295 + i * 0.122, -0.90, v, 3 - i * 2) for i, v in enumerate(("pass", "refuse", "detain", "settle", "seal")))
    for x, y, verdict, turn in stamps:
        stage.place(real.model(f"booth_stamp_{verdict}"), MM, (x, y, 0.005), turn=turn)
    flat = {"tip": -90, "pivot": (0.5, 0.5, 1)}
    near = -0.36 if size == "inner" else -0.44
    stage.place(room.work_order(), MM, (-0.16, near - 0.02, 0.010), turn=14, **flat)
    stage.place(room.transit_card(), MM, (-0.10, near, 0.015), turn=-8, **flat)
    lamp = real.prop("booth_lamp", "booth_lamp_shade")
    stage.rig(lamp, MM, (0.62, -0.10, 0), pose={"shade": {"z": 4}})
    stage.light("SPOT", 14, "#FFD08A", (0.53, -0.10, 0.215), (0.40, -0.10, 0), 0.03, cone=150)
    clock = real.prop("booth_clock", "booth_clock_hour", "booth_clock_minute")
    stage.rig(clock, MM, (0.0, 0.39, 0.70), pose={"hour": {"z": -140}, "minute": {"z": -290}})
    stage.place(room.rail(700), MM, (0, 0.40, 0.62))

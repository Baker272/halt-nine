"""Frame 1: the booth at dusk, a passenger waiting, a suitcase open under the lamp."""

import math

import numpy as np
from mathutils import Matrix, Vector

from . import real
from .models import booth_room as room
from .stage import as_array

SAMPLES = 64
GRADE = {"exposure": 0.8, "bloom": 0.05}
MM = room.VOXEL_MM

# Metres. The counter top is Z = 0, the glass is at Y = GLASS.
GLASS = 0.33
WINDOW = (-0.36, 0.0)
FLOOR = -0.28
# Where things go in each shape of picture. The near square one has the window on the left and the desk on
# the right, and the tall one stacks Board, passenger and desk (Master 12.1).
LAYOUTS = {
    "inner": {
        "case": (0.27, -0.035), "board": (0.81, 0.20), "clock": (0.215, 0.60), "rows": 4, "stamps": (-0.57, 0.165, -0.545), "lever": (0.98, 0.0),
        "papers": (-0.34, -0.18), "tray": (0.62, -0.43), "passenger": (-0.96, 1.9), "queue": (-0.20, 3.7), "ground": -2.17,
    },
    "cover": {
        "case": (-0.27, -0.06), "board": (-0.36, 0.86), "clock": (0.30, 0.60), "rows": 7, "stamps": (-0.68, 0.160, -0.95), "lever": (0.10, 0.14),
        "papers": (-0.62, -0.56), "tray": (-0.14, -0.60), "passenger": (-0.80, 1.9), "queue": (0.16, 3.6), "ground": -2.42,
    },
}

# What the Board shows: its last pull, top row first.
SHOWN = (
    ("coin", 2), ("word", 4), ("paper", 3), ("body", 1), ("goods", 5),
    ("goods", 4), ("goods", 5), ("goods", 6), ("soot", 0), ("paper", 2),
    ("word", 1), ("body", 6), ("coin", 3), ("paper", 5), ("word", 2),
)


def build(stage, size):
    spots = LAYOUTS[size]
    _room(stage, spots)
    _outside(stage, spots)
    _desk(stage, spots)
    _suitcase(stage, spots["case"])
    _lamp(stage, spots["case"])
    stage.sky("#3C5468", 0.32)
    # Cold dusk through the glass, and a weak cold fill so shadows keep their shape.
    stage.light("AREA", 40, "#8FB4CC", (WINDOW[0], GLASS + 0.5, 0.75), (0.1, -0.3, 0), 1.0, 0.8)
    stage.light("AREA", 26, "#86A4BA", (-1.7, -2.2, 1.6), (0, 0, 0), 1.8)
    x, y = spots["case"]
    stage.light("AREA", 0.8, "#FFD3A0", (x + 0.12, y - 1.0, 0.34), (x + 0.02, y, 0.06), 0.3, spread=30)
    if size == "inner":
        stage.camera((0.02, -2.15, 1.30), (0.11, 0.1, 0.20), 47, focus=(0.1, 0.05, 0.1), aperture=5.6)
    else:
        stage.camera((-0.36, -2.6, 2.0), (-0.36, 0.0, 0.205), 47, focus=(-0.36, 0.05, 0.1), aperture=5.6)



def _room(stage, spots):
    left, bottom = WINDOW
    for x, z, wide, high in (
        (left - 0.5 - 0.55, -0.3, 220, 440), (left + 0.5 + 0.66, -0.3, 264, 440),
        (left, 0.775, 200, 225), (left, -0.3, 200, 60),
        (left, 1.9, 700, 60),
    ):
        stage.place(room.wall(wide, high), MM, (x, GLASS + 0.02, z))
    stage.place(real.model("booth_window"), MM, (left, GLASS, bottom))
    stage.place(room.rail(520), MM, (0.1, GLASS - 0.005, 1.02))
    for column, x in enumerate((left - 0.44, left + 0.015)):
        for corner in range(2):
            ice = as_array(room.frost(85, 58, 34 + 12 * ((column + corner) % 2)))
            ice = ice[::-1] if corner else ice
            stage.place(ice, MM, (x + 0.2125, GLASS + 0.012, bottom + 0.10))
    # The Board on the wall, with its last pull still showing.
    x, z = spots["board"]
    stage.place(real.model("booth_board_frame"), MM, (x, GLASS - 0.045, z))
    frame = real.recipe("booth_board_frame")
    flap = real.model("booth_flap")
    for cell, (suit, value) in enumerate(SHOWN):
        column, row = cell % 5, 2 - cell // 5
        at_x = x + ((frame.FIRST[0] + column * frame.STEP[0] + 16) - 101) * MM / 1000
        at_z = z + (frame.FIRST[1] + row * frame.STEP[1]) * MM / 1000
        stage.place(flap, MM, (at_x, GLASS - 0.045, at_z))
        stage.place(room.flap_face(suit, value), MM, (at_x, GLASS - 0.0575, at_z))
    for side in (-0.3, 0.3):
        stage.light("SPOT", 3.2, "#FFD9A0", (x + side, GLASS - 0.35, z + 1.0), (x + side * 0.8, GLASS, z + 0.35), 0.04, cone=95)
    clock = real.prop("booth_clock", "booth_clock_hour", "booth_clock_minute")
    stage.rig(clock, MM, (spots["clock"][0], GLASS - 0.025, spots["clock"][1]), pose={"hour": {"z": -140}, "minute": {"z": -285}})


def _outside(stage, spots):
    ground = spots["ground"]
    stage.place(np.full((200, 4, 200), _snow(), np.uint8), 50, (0, 5.5, ground - 0.2))
    walk = _waiting()
    stage.rig(walk[0], 25, (*spots["passenger"], ground), turn=8, pose=walk[1], only=walk[2])
    stage.rig(real.person("bundler", "fur_hat"), 25, (*spots["queue"], ground), turn=-12, pose={"head": {"y": 20}})
    stage.place(room.coach(), 50, (0.8, 6.4, ground - 0.55))
    stage.place(room.platform_lamp(), 25, (WINDOW[0] + 1.05, 4.6, ground))
    stage.light("POINT", 60, "#FFC777", (WINDOW[0] + 0.9, 4.2, ground + 2.8), size=0.15)
    stage.light("AREA", 260, "#7FA3BD", (0, 3.2, 3.6), (0, 3.2, 0), 6)
    # What the desk lamp throws on whoever stands at the glass.
    for who, tall, watts in (("passenger", 1.75, 2.6), ("queue", 1.35, 2.2)):
        face = Vector((*spots[who], ground + tall))
        stage.light("AREA", watts, "#FFD3A0", face + Vector((0.55, -1.0, -0.25)), face, 0.35, spread=70)
    # Fog in front of everything further off, thicker with distance.
    for i in range(7):
        y = 3.0 + i * 0.35
        stage.card(f"fog{i}", _fog(i), Matrix.Translation((0, y, ground + 1.8)), 9, 4.4, glow=0.32)
    _snowfall(stage)


def _snow():
    from .palette import all_materials
    return all_materials()["snow"]["id"]


def _waiting():
    """The passenger whose bag is on the desk, so the luggage hand is empty."""
    parts = real.person("porter", "felt_hat")
    pose = {"torso": {"x": 4}, "head": {"y": -22, "x": 12}, "arm_left": {"x": 14, "z": -6}, "arm_right": {"x": 20, "z": 4}}
    return parts, pose, [part[0] for part in parts if part[0] != "luggage"]


def _fog(seed):
    """One sheet of the Quiet: thick at the ground, thin above, with slow billows."""
    height, width = 220, 450
    up = np.linspace(1, 0, height)[:, None]
    across = np.linspace(0, 9, width)[None, :]
    wave = sum(np.sin(across * f + up * g + seed * h) / f for f, g, h in ((1.1, 3.0, 2.1), (2.3, 5.0, 4.4), (4.1, 9.0, 1.3)))
    thick = np.clip(0.30 - 0.22 * up + 0.05 * wave, 0.03, 0.6)
    card = np.empty((height, width, 4), np.float32)
    # Fog colour low down, night higher up.
    card[:, :, :3] = np.array((0.055, 0.115, 0.18)) * up[:, :, None] + np.array((0.24, 0.40, 0.50)) * (1 - up[:, :, None])
    card[:, :, 3] = thick
    return card


def _snowfall(stage):
    rolls = np.random.default_rng(9)
    flake = np.full((1, 1, 1), _snow(), np.uint8)
    for _ in range(260):
        y = rolls.uniform(0.55, 3.5)
        at = (rolls.uniform(-1.6, 1.0), y, rolls.uniform(-0.6, 1.5))
        stage.place(flake, rolls.uniform(7, 15), at, turn=rolls.uniform(0, 90), tip=rolls.uniform(0, 90))


def _desk(stage, spots):
    stage.place(room.wall(700, 560), MM, (0, -1.0, FLOOR), tip=-90, pivot=(0.5, 0.5, 0))
    counter = real.model("booth_counter")
    for row in range(spots["rows"]):
        for side in (-1, 0, 1):
            stage.place(counter, MM, (side * 1.2, 0.18 - row * 0.24, -0.28))
    stage.place(room.blotter(), MM, (spots["case"][0], spots["case"][1] - 0.09, 0))
    for i, verdict in enumerate(("pass", "refuse", "detain", "settle", "seal")):
        at = (spots["stamps"][0] + i * spots["stamps"][1], spots["stamps"][2], 0)
        stage.place(real.model(f"booth_pad_{verdict}"), MM, at, scale=0.92)
        stage.place(real.model(f"booth_stamp_{verdict}"), MM, (at[0], at[1], 0.018), turn=(-4, 3, -2, 5, -3)[i])
    if "tray" in spots:
        x, y = spots["tray"]
        stage.place(real.model("booth_tray"), MM, (x, y, 0), turn=5, scale=0.8)
        stage.place(real.model("tinned_peaches"), MM, (x - 0.10, y + 0.02, 0.012), turn=-12)
        stage.place(real.model("loaf"), MM, (x + 0.06, y, 0.012), turn=14)
    lever = real.prop("booth_lever", "booth_lever_arm")
    stage.rig(lever, MM, (*spots["lever"], 0), turn=-14, pose={"arm": {"x": 10}})
    flat = {"tip": -90, "pivot": (0.5, 0.5, 1)}
    stage.place(room.work_order(), MM, (*spots["papers"], 0), turn=11, **flat)
    stage.place(room.transit_card(), MM, (spots["papers"][0] + 0.06, spots["papers"][1] - 0.02, 0.005), turn=-9, **flat)


def _suitcase(stage, case):
    """The real case, cut at its seam and laid on its back with the handle towards the desk."""
    recipe = real.recipe("suitcase_oxblood")
    ids = as_array(real.model("suitcase_oxblood"))
    seam = recipe.SEAM
    step = MM / 1000
    # Turns the case's own metres (X, Z, Y in volume terms) so that its back lies on the mat.
    lying = (
        Matrix.Translation((case[0], case[1], recipe.DEPTH * step + 0.01)) @ Matrix.Rotation(math.radians(-3), 4, "Z")
        @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Rotation(math.radians(-90), 4, "X")
        @ Matrix.Translation((-recipe.WIDTH * step / 2, 0, -recipe.HEIGHT * step / 2))
    )
    base = ids.copy()
    base[:, :, :seam] = 0
    lid = ids.copy()
    lid[:, :, seam:] = 0
    stage.add(stage.mesh(base, MM), lying, "case")
    hinge = Matrix.Translation((0, seam * step, recipe.FEET * step))
    opened = lying @ hinge @ Matrix.Rotation(math.radians(97), 4, "X") @ hinge.inverted()
    stage.add(stage.mesh(lid, MM), opened, "lid")

    def put(volume, x, y, z, angle, frame=lying, standing=False, mm=MM):
        """Lays an item in the case. (x, y) is its middle and z the depth its back rests at."""
        size = volume.size
        about = Matrix.Translation(-Vector((size[0] / 2, size[2], size[1] / 2)) * mm / 1000)
        if standing:
            about = Matrix.Rotation(math.radians(90), 4, "X") @ Matrix.Translation(-Vector((size[0] / 2, size[2] / 2, 0)) * mm / 1000)
        turned = Matrix.Rotation(math.radians(180 + angle), 4, "Y")
        stage.add(stage.mesh(volume, mm), frame @ Matrix.Translation(Vector((x, z, y)) * step) @ turned @ about, "item")

    floor = recipe.DEPTH - 3
    put(real.model("folded_shirt"), 69, 32, floor, 2)
    put(real.model("book"), 71, 31, floor - 8, -9)
    put(real.model("blanket_roll"), 34, 17, floor, 2)
    put(real.model("mittens"), 42, 42, floor, 0)
    put(real.model("alarm_clock"), 43, 42, floor - 8, 7)
    put(real.model("hand_mirror"), 19, 38, floor, -16)
    # Inside the lid: a strap, and a card from home. The lining there faces high Z.
    inside = seam - 13
    for volume, x, y, angle, off in ((room.postcard(), 60, 33, 6, 1), (room.lid_strap(), 48, 27, 0, 0)):
        size = volume.size
        spin = Matrix.Rotation(math.radians(angle), 4, "Y") @ Matrix.Rotation(math.pi, 4, "Z")
        middle = Matrix.Translation(-Vector((size[0] / 2, 1, size[1] / 2)) * step)
        stage.add(stage.mesh(volume, MM), opened @ Matrix.Translation(Vector((x, inside + 0.2 - off * 0.1, y)) * step) @ spin @ middle, "lid thing")


def _lamp(stage, case):
    lamp = real.prop("booth_lamp", "booth_lamp_shade")
    at = (case[0] + 0.33, 0.0, 0)
    stage.rig(lamp, MM, at, turn=0, pose={"shade": {"z": 6}})
    bulb = (at[0] - 0.09, 0.0, 0.215)
    stage.light("SPOT", 25, "#FFD08A", bulb, (bulb[0] - 0.03, 0, 0), 0.03, cone=135)

"""The booth with the game's models, places and cameras, in the light of the hero frames.

Places and shots come from light/layout.py. The picture is the hole between the panels, as each screen shows
it with a passenger at the window.
"""

import math

import numpy as np
from mathutils import Matrix, Vector

from light import booth, layout, room, times
from light.bake import WATTS_PER_STRENGTH, Room, shine, to_blender

from haltvox.volume import Volume

from . import plate, real
from .booth import SHOWN, _fog
from .models import booth_room
from .stage import as_array

SAMPLES = 64
GRADE = {"exposure": 0.8, "bloom": 0.05}
SIZES = {size: layout.pixels(size) for size in layout.HOLES}
# In Blender's axes, inside the booth and in line with the open half of the window.
FACE_FROM = (-0.2, -0.75, 0.55)
# PersonAtWindow.cs
PLACE, CHIN, USUAL_CHIN, KEPT = layout.PERSON, 0.33, 1.83, 0.12
# One voxel of a paper model in millimetres.
PAPER_MM = 4
# Outside.cs
GROUND, FIGURES_AT = -2.05, -1.6


# What the bake holds at strength 1.2 in the game is as bright as this share of it in the picture.
SHARE = 0.7


def build(stage, size, time="day"):
    now = times.TIMES[time]
    is_train_in = time == "day"
    loose = [thing for thing in room.loose() if thing.name != "bag"]
    guests = _passenger("porter", "felt_hat") if is_train_in else ()
    for thing in (*room.still(), *loose, *_flaps(), *guests, *_outside(is_train_in)):
        stage.add(stage.mesh(thing.ids, thing.voxel_mm, thing.name), Matrix.Translation(to_blender(thing.corner)), thing.name)
    if is_train_in:
        _open_bag(stage)
        _papers(stage)
    lamp = booth.LAMP
    way = to_blender(lamp["aim"]) - to_blender(lamp["place"])
    key = stage.light("POINT", now.lamp * 3.1 * WATTS_PER_STRENGTH, "#FFDDA8", to_blender(lamp["place"]), size=0.03)
    Room.narrow(key.data, way, lamp["cone"], lamp["core"])
    stage.light("POINT", now.lamp * 0.34 * WATTS_PER_STRENGTH, "#FFCF95", to_blender(lamp["bulb"]), size=0.02)
    if time == "day":
        # As in the approved picture: dusk through the window, the dim room, and a cold night outside.
        stage.sky("#3C5468", 0.32)
        stage.light("AREA", 28, "#8FB4CC", (-0.5, 0.83, 0.81), (-0.04, 0.03, 0.06), 1.0, 0.8)
        stage.light("AREA", 26, "#86A4BA", (-1.7, -2.2, 1.6), (0, 0, 0), 1.8)
    else:
        shine(stage, now, SHARE)
    board = to_blender(layout.BOARD) + Vector((0.505, 0, 0))
    for side in (-0.3, 0.3):
        stage.light("SPOT", 3.2, "#FFD9A0", board + Vector((side, -0.35, 1.0)), board + Vector((side * 0.8, 0, 0.35)), 0.04, cone=95)
    face = stage.light("POINT", 0.6 * WATTS_PER_STRENGTH, "#FFE0C0", FACE_FROM, size=0.1)
    Room.narrow(face.data, to_blender((-0.27, 0.48, 0.45)) - Vector(FACE_FROM), 34, 14)
    stage.light("POINT", 4, "#FFC777", (0.05, 3.3, GROUND + 2.2), size=0.15)
    stage.light("AREA", 200 * now.night, "#7FA3BD", (0, 3.0, 3.6), (0, 3.0, 0), 6)
    for i in range(7):
        stage.card(f"fog{i}", _haze(i, now), Matrix.Translation((0, 1.9 + i * 0.35, GROUND + 1.8)), 9, 4.4, glow=0.32)
    _camera(stage, size, *layout.SHOTS[size])


def _haze(i, now):
    card = _fog(i)
    foot, top = (np.array(colour) / 0.32 for colour in now.haze)
    up = np.linspace(1, 0, card.shape[0])[:, None, None]
    card[:, :, :3] = top * up + foot * (1 - up)
    return card


def _open_bag(stage):
    """The packed suitcase as BagStand.cs opens it: the front swings down towards the player."""
    ids = plate.packed()
    low, high = next((low, high) for name, _, low, high in real.recipe("suitcase_oxblood").SPACES if name == "main")
    box = (slice(low[0], high[0]), slice(low[1], high[1]), slice(0, low[2]))
    front = as_array(real.model("suitcase_oxblood"))[box]
    ids[box] = 0
    step = room.MM / 1000
    corner = [layout.BAG[axis] - (ids.shape[axis] / 2 * step if axis != 1 else 0) for axis in range(3)]
    stage.add(stage.mesh(ids, room.MM), Matrix.Translation(to_blender(corner)), "bag")
    # Its lower edge is the hinge, and it comes to lie on the desk with the lining up.
    hinge = to_blender((corner[0] + low[0] * step, 0.012, corner[2]))
    stage.add(stage.mesh(front, room.MM), Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(90), 4, "X"), "front")


def _papers(stage):
    names = ("medical_slip", "work_order", "passport")
    for i, (name, turn) in enumerate(zip(names, (-7, 6, -3))):
        paper = real.model(f"booth_paper_{name}")
        share = 1 - i / (len(names) - 1)
        x, z = (layout.PAPERS["from"][axis] * (1 - share) + layout.PAPERS["to"][axis] * share for axis in range(2))
        # Drawn standing with its face to the viewer, so it is laid on its back.
        middle = Matrix.Translation(-Vector((paper.size[0] / 2, paper.size[2] / 2, paper.size[1] / 2)) * PAPER_MM / 1000)
        lying = Matrix.Translation(to_blender((x, 0.004 + i * 0.006, z))) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.radians(-90), 4, "X")
        stage.add(stage.mesh(paper, PAPER_MM), lying @ middle, name)


def _flaps():
    frame = real.recipe("booth_board_frame")
    for cell, (suit, value) in enumerate(SHOWN):
        column, row = cell % 5, 2 - cell // 5
        corner = (frame.FIRST[0] + column * frame.STEP[0], frame.FIRST[1] + row * frame.STEP[1], 3)
        place = tuple(room.BOARD[axis] + corner[axis] * room.MM / 1000 for axis in range(3))
        yield room.Thing("print", as_array(booth_room.flap_face(suit, value)), room.MM, place)


def _rig(parts, corner_of_root):
    corners = {}
    for name, volume, parent, joint, pivot, _ in parts:
        step = 0.025
        corners[name] = corner_of_root if parent is None else tuple(corners[parent][i] + (joint[i] - pivot[i]) * step for i in range(3))
        yield room.Thing(name, as_array(volume), step * 1000, corners[name])


def _passenger(name, hat):
    """Everyone stands so that their face is at the glass, as PersonAtWindow does it."""
    parts = [part for part in real.person(name, hat) if part[0] != "luggage"]
    named = {part[0]: part for part in parts}
    (_, _, _, body, body_pivot, _), (_, _, _, head, head_pivot, _), (_, _, _, leg, leg_pivot, _) = (named[n] for n in ("torso", "head", "leg_left"))
    chin = (body[1] - body_pivot[1] + head[1] - head_pivot[1]) * 0.025
    standing = chin + (leg_pivot[1] - leg[1]) * 0.025
    middle = -(body[0] - body_pivot[0] + head[0]) * 0.025
    yield from _rig(parts, (PLACE[0] + middle, CHIN + (standing - USUAL_CHIN) * KEPT - chin, PLACE[2]))


def _outside(is_train_in):
    # Ice in the corners of the half that stays shut.
    frost = as_array(real.model("booth_frost"))
    yield room.Thing("frost", frost, room.MM, (-0.955, 0.12, 0.35))
    yield room.Thing("frost", frost[::-1], room.MM, (-0.505 - frost.shape[0] * room.MM / 1000, 0.12, 0.35))
    snow = np.full((200, 4, 120), booth_room.PictureVolume(1, 1, 1)._ids["snow"], np.uint8)
    yield room.Thing("snow", snow, 50, (-5.0, GROUND - 0.2, 0.9))
    yield _house()
    yield room.stood("platform lamp", real.model("booth_platform_lamp"), (0.05, GROUND - 0.45, 3.7), 25)
    if not is_train_in:
        return
    coach = real.model("booth_coach")
    yield room.Thing("coach", as_array(coach), 50, (-0.6 - coach.size[0] * 0.025, GROUND - 0.35, 4.3))
    for name, x, z in (("bundler", -0.72, 2.3), ("knitter", -1.5, 2.7), ("stilts", 0.2, 2.9)):
        yield from _rig(real.person(name), (x, FIGURES_AT, z))


def _house():
    """The other side of the tracks."""
    house = Volume(120, 60, 4)
    house.box((0, 0, 1), (120, 52, 4), "stone_dark")
    house.box((0, 50, 0), (120, 53, 4), "snow")
    for x in range(6, 114, 18):
        for pane in range(4):
            left, low = x + pane % 2 * 5, 26 + pane // 2 * 7
            house.box((left, low, 0), (left + 4, low + 6, 1), "lamp_glass")
    return room.Thing("house", as_array(house), 50, (-3.4, GROUND - 0.4, 6.8))


def _camera(stage, size, low, high, pitch, view):
    """The nearest place from which the whole box is in the picture, as BoothCamera.Fit finds it."""
    width, height = layout.pixels(size)
    at, ahead = layout.camera(low, high, pitch, view, width / height)
    # Blender's lens counts along the longer side of the picture.
    longer = math.tan(math.radians(view / 2)) * max(1, width / height)
    stage.camera(to_blender(at), to_blender(at + ahead), 18 / longer)

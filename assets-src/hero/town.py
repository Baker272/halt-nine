"""Frame 3: the town from above in snow, lamps on, the Quiet at the fence.

A snug place first: warm windows, neighbours talking, a snowman. Only then does the eye find the lamp that
is out at the back, the fence that is down, and one line of footprints from there to the bunkhouse. X runs right and Y away from the viewer, in metres, with
the middle of the 24 x 24 metre plot at zero.
"""

import math

import numpy as np
from mathutils import Vector
from PIL import Image

from . import real
from .fog import Fog
from .models import town as models
from .palette import all_materials
from .stage import linear

SAMPLES = 64
GRADE = {"exposure": 0.6, "bloom": 0.05, "miniature": (0.16, 0.80, 0.0035)}
MM = models.VOXEL_MM

HALF = 12.0
REACH = 26.0            # how far the ground runs from the middle
SNOW = 0.6              # height of flat snow above the bottom of the ground
LAMPS = ((-10.0, -3.2), (-1.4, 0.4), (3.8, -2.6), (10.9, -2.6), (-5.2, 9.6), (10.8, 6.0))
DEAD_LAMP = (4.0, 9.6)
BREACH = (6.0, HALF)    # where the fence is down
BUNK_DOOR = (-6.5, 0.6)

# Trodden ways between doors: points in order.
PATHS = (
    ((-6.5, 0.4), (-4.0, -1.0), (-0.4, -1.8), (2.6, -3.0)),
    ((-0.4, -1.8), (0.2, 1.6), (-0.6, 4.4)),
    ((-0.4, -1.8), (3.0, -0.6), (5.6, -0.4)),
    ((3.0, -0.6), (6.6, -2.6), (8.0, -3.6)),
    ((3.4, -0.6), (3.6, 4.0), (4.6, 7.2)),
)


def build(stage, size):
    heights = _heights()
    _ground(stage, heights)
    _track(stage)
    _buildings(stage)
    _fence(stage)
    _lamps(stage)
    _trees(stage, heights)
    _people(stage)
    stage.fog = _quiet()
    _snowfall(stage)
    stage.sky("#22384C", 0.34)
    moon = stage.light("SUN", 0.5, "#A9CBE4", (-20, 14, 30), (4, 0, 0))
    moon.data.angle = math.radians(4)
    if size == "inner":
        stage.camera((-3.5, -31.5, 26.0), (0.25, 0.6, 0.2), 49)
    else:
        stage.camera((-1.6, -31.0, 38.0), (0.9, 0.6, 0.2), 58)


# Ground

def _noise(rolls, size, cells):
    """Smooth hills between -1 and 1."""
    grid = rolls.uniform(-1, 1, (cells + 3, cells + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(grid).resize((size, size), Image.Resampling.BICUBIC))


def _grid(step):
    """Middles of cells over the whole ground, as X (first axis) and Y."""
    line = np.arange(-REACH + step / 2, REACH, step)
    return np.meshgrid(line, line, indexing="ij")


def _to_path(x, y, points):
    """Distance from every cell to a line through the points."""
    best = np.full(x.shape, 1e9)
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        dx, dy = bx - ax, by - ay
        along = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
        best = np.minimum(best, np.hypot(x - ax - along * dx, y - ay - along * dy))
    return best


def _heights():
    """How many voxels of snow stand on each 10 cm cell."""
    x, y = _grid(MM / 1000)
    rolls = np.random.default_rng(9)
    outside = np.maximum(np.maximum(np.abs(x), y) - HALF, 0)
    hills = _noise(rolls, len(x), 9) * 1.1 + _noise(rolls, len(x), 26) * 0.5
    high = SNOW * 10 + hills * np.clip(0.55 + outside * 0.8, 0, 4) + np.minimum(outside * 0.7, 7)
    # Snow piles up along the fence, and lies flat round the track.
    high += 2.2 * np.exp(-((outside - 0.6) ** 2) * 2) * (outside > 0)
    flat = np.clip((y + 9.5) / 2, 0, 1)
    high = high * flat + SNOW * 10 * (1 - flat)
    return np.clip(np.rint(high), 2, 22).astype(int)


def _ground(stage, heights):
    x, y = _grid(MM / 1000)
    number = {key: entry["id"] for key, entry in all_materials().items()}
    top = np.full(x.shape, number["snow"], np.uint8)
    heights = heights.copy()
    trodden = np.minimum.reduce([_to_path(x, y, path) for path in PATHS])
    ragged = 0.55 + 0.12 * np.sin(x * 5.1) + 0.12 * np.sin(y * 6.3)
    heights[trodden < ragged] = int(SNOW * 10) - 1
    top[trodden < ragged] = number["snow_trodden"]
    # One set of prints, from the break in the fence to the bunkhouse door.
    walk = np.array(((6.0, 15.5), BREACH, (4.4, 8.0), (1.6, 3.9), (-3.4, 1.0), BUNK_DOOR))
    legs = np.hypot(*np.diff(walk, axis=0).T)
    far = np.concatenate(([0], np.cumsum(legs)))
    for step, distance in enumerate(np.arange(0, far[-1], 0.6)):
        at = np.array([np.interp(distance, far, walk[:, axis]) for axis in (0, 1)])
        ahead = np.array([np.interp(min(distance + 0.1, far[-1]), far, walk[:, axis]) for axis in (0, 1)]) - at
        side = np.array((-ahead[1], ahead[0])) / (np.hypot(*ahead) + 1e-9)
        foot = at + side * (0.2 if step % 2 else -0.2)
        cell = np.floor((foot + REACH) / (MM / 1000)).astype(int)
        spot = (slice(cell[0], cell[0] + 2), slice(cell[1], cell[1] + 3))
        heights[spot] = heights[spot].min() - 2
        top[spot] = number["snow_trodden"]
    ground = np.zeros((len(x), heights.max() + 1, len(x)), np.uint8)
    level = np.arange(ground.shape[1])[None, :, None]
    ground[level < heights[:, None, :]] = number["snow"]
    skin = level == heights[:, None, :] - 1
    ground = np.where(skin, top[:, None, :], ground)
    stage.place(ground, MM, (0, 0, -SNOW))


def _track(stage):
    number = {key: entry["id"] for key, entry in all_materials().items()}
    length = int(REACH * 20)
    track = np.zeros((length, 5, 28), np.uint8)
    for x in range(0, length, 8):
        track[x : x + 3, 0:2, 2:26] = number["leather_strap"]
    track[:, 2:4, 6:8] = track[:, 2:4, 19:21] = number["steel"]
    stage.place(track, MM, (0, -10.6, -0.12))
    platform = np.zeros((170, 5, 40), np.uint8)
    platform[:, :4, 2:] = number["stone_dark"]
    platform[:, 3:5, :4] = number["wood"]
    platform[:, 4, 4:] = number["snow"]
    for z in range(4, 14):
        # Boots have kept the edge clear in front of the booth.
        ragged = 6 * abs(z - 8) + 3 * (z % 3)
        platform[24 + ragged : 140 - ragged, 4, z] = number["snow_trodden"]
    stage.place(platform, MM, (-1.2, -6.9, 0))


# Things that stand on it

def _buildings(stage):
    stage.place(models.booth(), MM, (-1.6, -6.4, 0.5))
    stage.place(models.bunkhouse(), MM, (-6.4, 3.0, -0.1))
    stage.place(models.kitchen(), MM, (-0.4, 6.4, -0.1))
    stage.place(models.boiler_house(), MM, (7.2, 2.0, -0.1))
    stage.place(models.cells(), MM, (8.6, -2.2, -0.1), turn=0)
    stage.place(models.water_tower(), MM, (-9.6, 8.6, -0.1), turn=12)
    stage.place(models.coal_heap(), MM, (4.2, 0.9, 0), turn=20)
    stage.place(models.wood_stack(), MM, (3.0, 5.2, 0), turn=8)
    stage.place(models.crates(), MM, (-6.6, -6.6, 0.5), turn=6)
    stage.place(models.bench(), MM, (4.6, -5.6, 0.5), turn=-3)
    stage.place(models.signal(), MM, (9.3, -8.5, -0.1))
    stage.place(models.rail_trolley(), MM, (-8.6, -10.6, 0.2), turn=0)
    stage.place(models.snowman(), MM, (-8.2, -2.2, 0), turn=18)
    # Smoke leans with the wind.
    for (x, y, z), start, count in (((8.3, 2.8, 9.2), 7, 26), ((0.72, 6.55, 4.25), 4, 13), ((-4.05, 3.35, 4.45), 4, 11)):
        stage.place(models.smoke(start, count), MM, (x, y, z), pivot=(0, 0, 0.5))
    # Light from windows and doors on the snow outside: (where, towards, watts, width).
    for at, towards, watts, wide in (
        ((-2.6, -8.1, 2.0), (-2.6, -10.4, 0), 90, 2.4), ((-9.3, 0.75, 1.3), (-9.4, -1.0, 0), 26, 0.9),
        ((-4.6, 0.75, 1.3), (-4.6, -1.0, 0), 26, 0.9), ((-3.3, 0.75, 1.3), (-3.2, -1.0, 0), 26, 0.9),
        ((-0.4, 4.45, 1.3), (-0.4, 2.7, 0), 30, 1.0), ((1.1, 4.45, 1.3), (1.2, 2.7, 0), 24, 0.8),
        ((6.5, -0.35, 0.9), (6.2, -2.6, 0), 110, 1.2), ((8.7, -0.3, 1.6), (8.8, -1.2, 0), 14, 0.9),
        ((-4.3, -6.6, 2.0), (-6.4, -6.6, 0), 30, 1.0),
    ):
        stage.light("AREA", watts, "#FFC27A", at, towards, wide, 0.9)


def _fence(stage):
    whole, broken = models.fence(), models.fence(gap=True)
    back = [((x + 1.0, HALF, 0.0), 0, 1) for x in np.arange(-HALF, HALF, 2) if abs(x + 1 - BREACH[0]) > 1.2]
    left = [((-HALF, y + 1.0, 0.0), 90, 1) for y in np.arange(-8, HALF, 2)]
    right = [((HALF, y + 1.0, 0.0), 90, 1) for y in np.arange(-8, HALF, 2)]
    stage.copies(whole, MM, back + left + right)
    stage.place(broken, MM, (BREACH[0] - 0.6, HALF, 0.0))


def _lamps(stage):
    stage.copies(models.lamp_post(), MM, [((x, y, 0), 0, 1) for x, y in LAMPS])
    stage.place(models.lamp_post(lit=False), MM, (*DEAD_LAMP, 0), roll=5)
    for x, y in LAMPS:
        stage.light("POINT", 120, "#FFBE6B", (x, y, 3.55), size=0.18)
        stage.light("POINT", 40, "#FFBE6B", (x, y, 2.3), size=0.3)


def _trees(stage, heights):
    rolls = np.random.default_rng(21)
    kinds = [models.pine(66, 33), models.pine(52, 27), models.pine(40, 23)]
    spots = [[], [], []]
    placed = []
    while len(placed) < 150:
        x, y = rolls.uniform(-24, 24), rolls.uniform(-21, 24)
        if (max(abs(x), y) < HALF + 2.2 and y > -15.5) or abs(y + 10.6) < 3.5 or (abs(x) < 5 and y < -10) or any(math.hypot(x - a, y - b) < 2.0 for a, b in placed):
            continue
        if abs(x - BREACH[0] - 0.6) < 2.6 and y < 16.5:
            continue
        placed.append((x, y))
        cell = tuple(int((v + REACH) / 0.1) for v in (x, y))
        at = (x, y, heights[cell] / 10 - SNOW - 0.2)
        spots[rolls.integers(3)].append((at, float(rolls.uniform(0, 360)), float(rolls.uniform(0.85, 1.35))))
    for kind, where in zip(kinds, spots):
        stage.copies(kind, MM, where)


def _people(stage):
    def without_bag(name, hat):
        parts = real.person(name, hat)
        return parts, [part[0] for part in parts if part[0] != "luggage"]

    # The one who went to look, with a lantern held up.
    guard, shown = without_bag("joiner", "flat_cap")
    at = Vector((4.7, 7.0, -0.05))
    stage.rig(guard, 25, at, turn=165, pose={"arm_right": {"x": 60}, "head": {"x": -6}, "leg_left": {"x": 14}, "leg_right": {"x": -12}}, only=shown)
    hand = at + Vector((-0.42, 0.55, 1.15))
    stage.place(models.lantern(), 25, hand - Vector((0, 0, 0.32)))
    stage.light("POINT", 55, "#FFC777", hand + Vector((0, 0.15, -0.1)), size=0.1)
    cook, shown = without_bag("cloaked", "rain_hood")
    stage.rig(cook, 25, (-5.0, -0.7, -0.1), turn=60, only=shown, pose={"head": {"y": -20}})
    stage.rig(real.person("porter", "felt_hat"), 25, (1.9, -6.6, 0.5), turn=35, pose={"head": {"y": 18}, "arm_left": {"x": 20}})
    stoker, shown = without_bag("bundler", "fur_hat")
    stage.rig(stoker, 25, (5.2, -1.7, -0.1), turn=60, only=shown, pose={"arm_left": {"x": 40}, "arm_right": {"x": -20}, "leg_left": {"x": -18}, "leg_right": {"x": 18}})
    # Two neighbours with time to talk.
    for name, x, y, turn, look in (("knitter", 1.7, 2.9, 55, 12), ("stilts", 3.0, 2.6, -70, -10)):
        parts, shown = without_bag(name, "wool_hat" if name == "knitter" else "straw_hat")
        stage.rig(parts, 25, (x, y, -0.05), turn=turn, only=shown, pose={"head": {"y": look, "x": 6}, "arm_left": {"x": 30}})
    # What stands in the Quiet. Easy to miss, on purpose: this is a home first (decision 60).
    pale = stage.material(all_materials()["hollow_pale"]["id"])
    for name, x, y, turn in (("stilts", 6.3, 13.8, 4),):
        parts = real.person(name)
        stage.rig(parts, 25, (x, y, 0.35), turn=turn, swap=pale, only=[part[0] for part in parts if part[0] != "luggage"])


# The Quiet

def _quiet():
    """Fog on every side. Lit lamps hold it off, and so do the rails."""
    count, step, cells = 56, 0.1, 520
    x, y = _grid(2 * REACH / cells)
    rolls = np.random.default_rng(4)
    broad = [_noise(rolls, cells, 11) for _ in range(2)]
    fine = [_noise(rolls, cells, 38) for _ in range(2)]
    # How deep a spot lies in the Quiet, in metres. It has leaked in round the lamp that is out.
    outside = np.maximum.reduce([np.abs(x) - HALF, y - HALF, -13.6 - y])
    leak = 3.9 - np.hypot((x - DEAD_LAMP[0] - 1.0) * 0.9, y - DEAD_LAMP[1] - 1.9)
    deep = np.maximum(outside + 0.2, leak * 0.6)
    deep = np.minimum(deep, (np.abs(y + 10.6) - 2.4) * 0.9)
    lit = np.zeros(x.shape)
    for lamp_x, lamp_y in LAMPS:
        away = np.hypot(x - lamp_x, y - lamp_y)
        deep = np.minimum(deep, (away - 2.3) * 0.9)
        lit += np.exp(-((away / 3.2) ** 2))
    cold, warm = np.array(linear("#B4CFD8")[:3], np.float32), np.array(linear("#F2B84B")[:3], np.float32)
    density = np.empty((count, cells, cells), np.float32)
    colour = np.empty((count, cells, cells, 3), np.float32)
    for i in range(count):
        up = i * step
        swell = broad[0] * math.cos(up * 0.9) + broad[1] * math.sin(up * 0.9)
        curl = fine[0] * math.cos(up * 2.1) + fine[1] * math.sin(up * 2.1)
        top = np.clip(deep, 0, 5) * 0.68 + 1.3 * swell + 0.75 * curl
        density[i] = 1.15 * np.clip((deep + 0.5 * swell + 0.5 * curl) / 1.4, 0, 1) * np.clip((top - up + 0.4) / 0.9, 0, 1)
        # Moonlight reaches the top of the bank and fades on the way down.
        bright = 0.17 + 0.60 * np.exp(-np.clip(top - up, 0, 9) * 0.8)
        colour[i] = cold * bright[:, :, None] + warm * 0.30 * lit[:, :, None]
    return Fog(REACH, step, density, colour)


def _snowfall(stage):
    rolls = np.random.default_rng(12)
    spots = []
    flake = models.PictureVolume(1, 1, 1)
    flake.set(0, 0, 0, "snow")
    for _ in range(700):
        at = (rolls.uniform(-16, 16), rolls.uniform(-20, 14), rolls.uniform(0.5, 16))
        spots.append((at, float(rolls.uniform(0, 90)), float(rolls.uniform(0.35, 0.8))))
    stage.unfogged += stage.copies(flake, MM, spots)

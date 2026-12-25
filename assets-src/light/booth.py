"""The light of the booth: where the points are, which lamps shine, and how the result is cleaned up."""

import hashlib
from dataclasses import replace

import numpy as np

from . import field, room
from .times import COLD, TIMES

# Every 8 cm, from just above the desk's lower edge to the wall. The last points along Z are a finger in
# front of the wall, so the box never holds what is behind it, and one height is a finger above the desk.
LOW, HIGH, COUNTS = (-1.9, -0.23, -0.74), (2.1, 1.69, 0.32), (51, 25, 14)
CARD = 0.01
# The lamp's bounce starts from small bright spots that few rays find, so it needs more of them.
SAMPLES = {"lamp": 1536, "still": 256}
# The lamps of BoothSet.cs and BoothMood.cs. The game's own have to hang here too, or light and bounce tell two
# stories. The bulb under the shade shines with a share of the key lamp's strength.
LAMP = {"place": [0.0, 0.95, -0.42], "aim": [0.2, 0.08, 0.0], "cone": 58.0, "core": 8.0, "bulb": [0.61, 0.2, 0.125], "bulb_share": 0.11}
MATERIAL_FIELDS = ("dark", "middle", "light", "smoothness", "metallic")


def points(low, high, counts):
    """All points of the box as an array of counts x 3."""
    axes = [np.linspace(low[i], high[i], counts[i]) for i in range(3)]
    return np.stack(np.meshgrid(*axes, indexing="ij"), -1)


def buried(things, spots):
    """True for every spot that lies inside something."""
    flat = spots.reshape(-1, 3)
    inside = np.zeros(len(flat), bool)
    for thing in things:
        cell = np.floor((flat - thing.corner) / (thing.voxel_mm / 1000) + 1e-6).astype(int)
        within = np.all((cell >= 0) & (cell < thing.ids.shape), 1)
        if thing.closed:
            inside |= within
        else:
            x, y, z = cell[within].T
            inside[np.nonzero(within)[0]] |= thing.ids[x, y, z] > 0
    return inside.reshape(spots.shape[:3])


def spread(light, empty):
    """Gives buried points the light of their neighbours, so that nothing dark leaks out of walls.

    light is x, y, z, side, colour. Works outward one ring at a time.
    """
    light, empty = light.copy(), empty.copy()
    light[empty] = 0
    while empty.any() and not empty.all():
        total, count = np.zeros_like(light), np.zeros(empty.shape)
        for axis in range(3):
            for step in (-1, 1):
                here, there = [slice(None)] * 3, [slice(None)] * 3
                here[axis], there[axis] = (slice(1, None), slice(None, -1)) if step > 0 else (slice(None, -1), slice(1, None))
                here, there = tuple(here), tuple(there)
                total[here] += light[there] * ~empty[there][..., None, None]
                count[here] += ~empty[there]
        reached = empty & (count > 0)
        light[reached] = total[reached] / count[reached][:, None, None]
        empty &= ~reached
    return light


def calmed(light):
    """Takes off single hot points, which are noise: nothing may be brighter than its brightest neighbour."""
    around = np.pad(light, [(1, 1)] * 3 + [(0, 0)] * 2)
    middle = slice(1, -1)
    neighbours = [
        around[tuple(cut if axis == at else middle for at in range(3))] for axis in range(3) for cut in (slice(2, None), slice(None, -2))
    ]
    return np.minimum(light, np.max(neighbours, 0))


def _without_glass(things):
    """The bulb is a lamp here. Its glass, a finger away from the light, would only add noise."""
    from haltvox.volume import load_materials

    glass = load_materials()["lamp_glass"]["id"]
    for thing in things:
        yield replace(thing, ids=np.where(thing.ids == glass, 0, thing.ids).astype(np.uint8)) if thing.name == "booth_lamp.shade" else thing


def inputs(time):
    """One number for everything the bake of a time of day depends on, so that a stale file can be told without Blender."""
    from hero.palette import all_materials

    table = {entry["id"]: entry for entry in all_materials().values()}
    total, used = hashlib.sha256(), set()
    for thing in room.still():
        used |= set(np.unique(thing.ids).tolist()) - {0}
        total.update(repr((thing.ids.shape, thing.voxel_mm, [round(c, 6) for c in thing.corner], thing.closed)).encode())
        total.update(thing.ids.tobytes())
    for number in sorted(used):
        total.update(repr([table[number][name] for name in MATERIAL_FIELDS]).encode())
    total.update(repr((LOW, HIGH, COUNTS, CARD, sorted(SAMPLES.items()), sorted(LAMP.items()))).encode())
    total.update(repr((COLD, TIMES[time].sky, TIMES[time].lights)).encode())
    return total.hexdigest()[:16]


def bake(what):
    """One layer as x, y, z, side, colour: the bounce of the lamp, or the light from outside at a time of day. Needs Blender."""
    from .bake import Room

    things = list(_without_glass(room.still()))
    spots = points(LOW, HIGH, COUNTS)
    flat = spots.reshape(-1, 3)
    layer = "lamp" if what == "lamp" else "still"
    booth = Room(things, layer, LAMP, TIMES.get(what))
    found = booth.arriving(np.repeat(flat, 6, 0), np.tile(np.arange(6), len(flat)), CARD, SAMPLES[layer], indirect_only=layer == "lamp")
    return calmed(spread(found.reshape(*COUNTS, 6, 3).astype(np.float64), buried(things, spots)))


def light(time, lamp, still):
    return field.Light(LOW, HIGH, {"lamp": lamp, "still": still}, {"lamp": LAMP, "inputs": inputs(time)})

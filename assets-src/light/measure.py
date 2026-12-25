"""Measures the layout on every screen: is everything big enough to tap, and does anything stand in the way?

    python3 assets-src/light/measure.py        (prints the table, needs numpy)
"""

import sys
from functools import cache
from pathlib import Path

import numpy as np

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from light import layout, room

SMALLEST = 48
TAPPED = ("stamp_pass", "stamp_refuse", "stamp_detain", "stamp_settle", "stamp_seal", "bag", "booth_scale", "booth_xray_cabinet", "face")
# From the chin to the top of the head, for people of usual height, and half as wide as the head.
FACE = ((layout.PERSON[0] - 0.19, 0.33, 0.40), (layout.PERSON[0] + 0.19, 0.72, 0.40))


@cache
def _things():
    return (*room.still(), *room.loose())


@cache
def _boxes():
    boxes = {"face": tuple(map(np.array, FACE))}
    for thing in _things():
        # A stamp and its pad are one thing to a finger.
        name = thing.name.split(".")[0].replace("pad_", "stamp_")
        low = np.array(thing.corner)
        high = low + np.array(thing.ids.shape) * thing.voxel_mm / 1000
        if name in boxes:
            low, high = np.minimum(low, boxes[name][0]), np.maximum(high, boxes[name][1])
        boxes[name] = (low, high)
    return boxes


def _on(size, box):
    corners = [[box[i >> axis & 1][axis] for axis in range(3)] for i in range(8)]
    places = layout.seen(size, corners)
    return places.min(0), places.max(0)


def measure():
    """For each screen what of each thing can be seen, in units of 1/160 inch: {size: {name: (wide, high)}}."""
    boxes = _boxes()
    table = {}
    for size in layout.HOLES:
        unit = np.array(layout.pixels(size)) / layout.HOLES[size]["unit"]
        table[size] = {}
        for name in TAPPED:
            low, high = _on(size, boxes[name])
            table[size][name] = tuple((np.clip(high, 0, 1) - np.clip(low, 0, 1)) * unit)
    return table


def problems():
    found = [
        f"{size}: {name} is only {wide:.0f} by {high:.0f}"
        for size, things in measure().items() for name, (wide, high) in things.items() if min(wide, high) < SMALLEST
    ]
    boxes = _boxes()
    for size in layout.HOLES:
        face_low, face_high = _on(size, boxes["face"])
        if face_low.min() < 0 or face_high.max() > 1:
            found.append(f"{size}: the face is cut off")
        for thing in _things():
            if thing.name.split(".")[0] not in ("booth_scale", "bag", "booth_lamp"):
                continue
            solid = np.argwhere(thing.ids > 0) + 0.5
            places = layout.seen(size, thing.corner + solid * thing.voxel_mm / 1000)
            if ((places > face_low) & (places < face_high)).all(1).any():
                found.append(f"{size}: {thing.name} stands in front of the face")
        # Papers are flat, so only their nearest edge can disappear behind the stamps.
        (from_x, from_z), (to_x, to_z) = layout.PAPERS["from"], layout.PAPERS["to"]
        nearest = _on(size, ((from_x, 0, from_z), (to_x, 0, from_z)))[0][1]
        for name in TAPPED[:5]:
            low, high = _on(size, boxes[name])
            if high[1] > nearest:
                found.append(f"{size}: {name} hides half of a paper")
    return found


if __name__ == "__main__":
    result = measure()
    print("| | " + " | ".join(result) + " |")
    print("|---" * (len(result) + 1) + "|")
    for thing in TAPPED:
        print(f"| {thing} | " + " | ".join(f"{result[size][thing][0]:.0f} x {result[size][thing][1]:.0f}" for size in result) + " |")
    wrong = problems()
    print("\n".join(wrong) if wrong else "Everything fits.")
    sys.exit(bool(wrong))

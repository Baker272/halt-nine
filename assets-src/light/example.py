"""A tiny made-up light file with the answers next to it, for testing a shader or a reader."""

import math

import numpy as np

from . import field

# Different along every axis, so that mixing up two axes gives a wrong answer.
COUNTS = (2, 3, 4)
LOW, HIGH = (-0.2, 0.0, -0.3), (0.2, 0.5, 0.3)
_SLANT = math.sqrt(0.5)
ASKED = (
    ("on the lowest corner, facing up", (-0.2, -0.02, -0.3), (0, 1, 0)),
    ("on the highest corner, facing the player", (0.2, 0.5, 0.32), (0, 0, -1)),
    ("in the middle, facing right", (0.0, 0.25, 0.0), (1, 0, 0)),
    ("in the middle, facing left", (0.0, 0.25, 0.0), (-1, 0, 0)),
    ("off the middle, facing down", (0.1, 0.4, -0.12), (0, -1, 0)),
    ("off the middle, facing away", (-0.07, 0.1, 0.2), (0, 0, 1)),
    ("slanted between up and the player", (0.05, 0.2, 0.05), (0, _SLANT, -_SLANT)),
    ("far outside, where the nearest side of the box counts", (3.0, -2.0, 0.0), (0, 1, 0)),
)


def build():
    x, y, z, side = np.meshgrid(*(np.arange(n) for n in (*COUNTS, 6)), indexing="ij")
    lamp = np.stack([0.05 + 0.3 * x + 0.02 * side, 0.04 + 0.2 * y + 0.03 * side, 0.02 + 0.1 * z + 0.01 * side], -1)
    # Bright enough to need more than one power of two.
    still = np.stack([0.01 + 0.5 * z * side, 0.02 + 1.5 * x * y, 0.03 + 0.25 * (5 - side)], -1)
    light = field.Light(LOW, HIGH, {"lamp": lamp, "still": still})
    # The answers come from what the file holds after packing, as the game sees it.
    stored = field.Light(LOW, HIGH, {name: field.unpack(field.pack(layer)) for name, layer in light.layers.items()})
    spots, normals = [a[1] for a in ASKED], [a[2] for a in ASKED]
    found = {name: field.sample(stored, name, spots, normals) for name in stored.layers}
    light.about["answers"] = [
        {
            "where": where, "spot": list(spot), "normal": [round(n, 6) for n in normal],
            **{name: [round(float(c), 5) for c in found[name][i]] for name in found},
        }
        for i, (where, spot, normal) in enumerate(ASKED)
    ]
    return light

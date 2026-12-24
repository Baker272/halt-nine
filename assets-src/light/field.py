"""The light file: a box of points, and for each point the light that arrives from six sides.

The format is described in the README of the package com.haltnine.film. This module is the one place
that packs, unpacks and samples it, so what sample() returns is what the shader has to show.
"""

import json
from dataclasses import dataclass, field

import numpy as np

VERSION = 1
# The way a surface looks, in the order of the file: right, left, up, down, away, near.
SIDES = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
# A surface asks for its light a little in front of itself, so that it never mixes in what is behind it.
LIFT = 0.02


@dataclass
class Light:
    low: tuple
    high: tuple
    # Layer name to an array of x, y, z, side, colour.
    layers: dict
    # More fields for the header, such as where the baked lamp hangs.
    about: dict = field(default_factory=dict)

    @property
    def counts(self):
        return next(iter(self.layers.values())).shape[:3]


def pack(colours):
    """Linear colours (.., 3) as one 32 bit number each: 9 bits per colour and 5 bits for their common power of two."""
    colours = np.clip(np.nan_to_num(colours), 0, 65408.0)
    most = colours.max(-1)
    power = np.maximum(-16, np.frexp(np.maximum(most, 2.0**-20))[1] - 1) + 1
    # Rounding up may need one more power.
    power += np.floor(most / 2.0 ** (power - 9) + 0.5) >= 512
    whole = np.floor(colours / 2.0 ** (power - 9)[..., None] + 0.5).astype(np.uint32)
    return (whole[..., 0] | whole[..., 1] << 9 | whole[..., 2] << 18 | (power + 15).astype(np.uint32) << 27).astype("<u4")


def unpack(numbers):
    numbers = np.asarray(numbers, np.uint32)
    whole = np.stack([numbers >> shift & 511 for shift in (0, 9, 18)], -1).astype(np.float64)
    return whole * 2.0 ** ((numbers >> 27).astype(int) - 24)[..., None]


def to_bytes(light):
    """Layer after layer. In a layer X runs fastest, then Y, then Z, then the side."""
    return b"".join(pack(layer).transpose(3, 2, 1, 0).tobytes() for layer in light.layers.values())


def header(light):
    facts = {"version": VERSION, "low": list(light.low), "high": list(light.high), "counts": list(light.counts)}
    facts.update(lift=LIFT, layers=list(light.layers), **light.about)
    return facts


def from_files(text, data):
    facts = json.loads(text)
    if facts["version"] != VERSION:
        raise ValueError(f"light file version {facts['version']}, wanted {VERSION}")
    x, y, z = facts["counts"]
    wanted = len(facts["layers"]) * 6 * x * y * z * 4
    if len(data) != wanted:
        raise ValueError(f"light file has {len(data)} bytes, wanted {wanted}")
    numbers = np.frombuffer(data, "<u4").reshape(-1, 6, z, y, x).transpose(0, 4, 3, 2, 1)
    layers = {name: unpack(numbers[i]) for i, name in enumerate(facts["layers"])}
    about = {key: value for key, value in facts.items() if key not in ("version", "low", "high", "counts", "lift", "layers")}
    return Light(tuple(facts["low"]), tuple(facts["high"]), layers, about)


def sample(light, name, spots, normals):
    """The light on surfaces: spots (n, 3) in metres, normals (n, 3) of length 1. Returns (n, 3)."""
    layer = light.layers[name]
    spots, normals = np.asarray(spots, np.float64), np.asarray(normals, np.float64)
    low, high, counts = np.array(light.low), np.array(light.high), np.array(light.counts)
    at = np.clip((spots + normals * LIFT - low) / (high - low), 0, 1) * (counts - 1)
    first = np.clip(at.astype(int), 0, counts - 2)
    part = at - first
    found = np.zeros((len(spots), 3))
    for axis in range(3):
        side = axis * 2 + (normals[:, axis] < 0)
        for corner in range(8):
            step = np.array([corner >> i & 1 for i in range(3)])
            share = np.prod(np.where(step, part, 1 - part), 1) * normals[:, axis] ** 2
            x, y, z = (first + step).T
            found += layer[x, y, z, side] * share[:, None]
    return found

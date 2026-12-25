"""Where everything in the booth stands, and what the camera shows of it on each screen.

Same axes and metres as BoothSet.cs: X right, Y up, Z away from the player, the origin on the desk top.
The bake, the compare picture and docs/briefs/LAYOUT-booth.md all follow this file.
"""

import math

import numpy as np

DESK_FRONT = -0.66
DESK_MIDDLE = 0.15
# The desk parts are 0.72 deep. One row of counter fills the gap up to the wall.
COUNTER_BACK = 0.30
WALL_FRONT = 0.33

BAG = (0.30, 0.0, 0.10)
# From the middle of the bag.
BLOTTER = (0.0, -0.004, -0.19)
LAMP = (0.60, 0.0, 0.10)
SCALE = (-0.84, 0.0, 0.0)
CABINET = (0.78, 0.0, -0.02)
LEVER = (1.57, 0.0, 0.0)
TRAY = (0.49, 0.0, -0.50)
BOARD = (0.42, 0.57, 0.26)
CLOCK = (0.12, 0.66, 0.28)
WINDOW = (-0.5, 0.06, 0.335)
PERSON = (-0.26, 0.0, 0.5)
STAMPS = {"first": (-0.60, 0.0, -0.56), "step": 0.18}
# Papers slide in from the sill and come to rest between these two places (X, Z).
PAPERS = {"from": (-0.37, -0.17), "to": (-0.11, -0.03), "reach": (-0.50, -0.42, 0.0, 0.24)}

# The hole between the panels with a passenger at the window: its share of the whole screen (left, bottom,
# right, top), the screen, and the pixels in a unit of 1/160 inch. Estimated from Booth.uss and a real frame.
HOLES = {
    "cover": {"screen": (1080, 2520), "hole": (0.0, 0.495, 1.0, 0.94), "unit": 2.5},
    "inner": {"screen": (2504, 2256), "hole": (0.0, 0.195, 0.5, 0.933), "unit": 2.4},
    "half": {"screen": (2504, 2256), "hole": (0.0, 0.52, 1.0, 0.933), "unit": 2.4},
    "mac": {"screen": (2560, 1600), "hole": (0.254, 0.21, 0.746, 0.93), "unit": 1.86},
}

# The resting shot: the box to show (low, high), how far the camera looks down, and how tall its view is, both
# in degrees. The view is that of the hole alone. The box may reach far behind the wall: that lifts the view off the
# front of the desk and changes nothing about its size.
SHOTS = {
    "cover": ((-0.60, 0.0, -0.64), (0.65, 0.72, 2.0), 28, 40),
    "inner": ((-0.61, 0.0, -0.64), (0.66, 0.95, 2.0), 33, 48),
    "half": ((-1.0, 0.0, -0.66), (1.3, 0.82, 0.33), 25, 30),
    "mac": ((-0.61, 0.0, -0.64), (0.66, 0.72, 1.5), 28, 40),
}
# The shots from close by. The first four fit every hole, the wide ones are for half open.
CLOSE = {
    "bag": ((-0.02, 0.0, -0.28), (0.62, 0.36, 0.15), 30, 30),
    "plate": ((0.76, 0.0, -0.04), (1.50, 0.56, 0.0), 6, 30),
    "board": ((0.39, 0.54, 0.2), (1.46, 1.41, 0.3), 2, 30),
    "lever": ((0.39, 0.02, 0.0), (1.76, 1.41, 0.3), 3, 30),
    "board_wide": ((0.0, -0.02, 0.0), (1.85, 1.41, 0.3), 3, 30),
}


def pixels(size):
    """How many pixels wide and high the hole is."""
    (width, height), (left, bottom, right, top) = HOLES[size]["screen"], HOLES[size]["hole"]
    return round(width * (right - left)), round(height * (top - bottom))


def stamp(index):
    x, y, z = STAMPS["first"]
    return x + index * STAMPS["step"], y, z


def _axes(pitch):
    angle = math.radians(pitch)
    return np.array(((1.0, 0.0, 0.0), (0.0, math.cos(angle), math.sin(angle)), (0.0, -math.sin(angle), math.cos(angle))))


def camera(low, high, pitch, view, aspect):
    """Where the camera stands and which way it looks, so that the box just fits."""
    up = math.tan(math.radians(view / 2))
    side = up * aspect
    axes = _axes(pitch)
    corners = np.array([[(low, high)[i >> axis & 1][axis] for axis in range(3)] for i in range(8)])
    x, y, z = axes @ corners.T
    low_x, high_x, low_y, high_y = (x + side * z).min(), (x - side * z).max(), (y + up * z).min(), (y - up * z).max()
    depth = min((low_x - high_x) / (2 * side), (low_y - high_y) / (2 * up))
    return axes.T @ ((low_x + high_x) / 2, (low_y + high_y) / 2, depth), axes[2]


def seen(size, places):
    """Where places land in the hole, from 0 to 1 with the origin at the lower left."""
    low, high, pitch, view = SHOTS[size]
    width, height = pixels(size)
    at, _ = camera(low, high, pitch, view, width / height)
    x, y, z = _axes(pitch) @ (np.asarray(places, float).reshape(-1, 3) - at).T
    up = math.tan(math.radians(view / 2))
    return np.stack((x / z / up / (width / height), y / z / up), 1) / 2 + 0.5

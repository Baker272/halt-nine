"""Class A. A flat flask of fog, corked and wired shut."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

VOXEL_MM = 5
SPACES = ()

# F fog, g glass, w cork, b brass, r wax.
FACE = (
    ".....rrrrrr.....",
    ".....wwwwww.....",
    "....bbbbbbbb....",
    ".....gFFFFg.....",
    ".....gFFFFg.....",
    "...ggFFFFFFgg...",
    "..gFFFFFFFFFFg..",
    ".gFFFFFFFFFFFFg.",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "bbbbbbbbbbbbbbbb",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    "gFFFFFFFFFFFFFFg",
    ".gFFFFFFFFFFFFg.",
    "..gggggggggggg..",
)
# Recessed curl in the front face, so the fog seems to turn.
CURL = (
    "..xxxxxx..",
    ".x......x.",
    "x..xxx...x",
    "x.x...x..x",
    "x.x..xx..x",
    "x..x....x.",
    ".x..xxxx..",
    "..x.......",
    "...xxxxx..",
)
LEGEND = {"F": "bottled_fog", "g": "flask_glass", "w": "wood", "b": "brass", "r": "enamel_signal_red"}
DEPTH = 6


def build():
    flask = Volume(len(FACE[0]), len(FACE), DEPTH)
    stencil(flask, FACE, LEGEND, 1, DEPTH - 1)
    body = tuple(row.replace("r", ".").replace("w", ".") for row in FACE)
    stencil(flask, ("." * 16,) * 3 + body[3:], LEGEND, 0, DEPTH)
    stencil(flask, CURL, {"x": None}, 0, 1, left=3, bottom=4)
    return flask.trimmed()

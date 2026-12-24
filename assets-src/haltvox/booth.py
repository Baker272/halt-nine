"""Shapes the five stamps share. Each has its own knob and mark, so colour is never the only clue."""

from .shapes import cylinder, stencil
from .volume import Volume

SIDE = 24

# Marks are read from the front of the stamp. No letters, on purpose.
MARKS = {
    "pass": ("....x....", "....xx...", "xxxxxxx..", "xxxxxxxx.", "xxxxxxx..", "....xx...", "....x...."),
    "refuse": ("xx.....xx", ".xx...xx.", "..xx.xx..", "...xxx...", "..xx.xx..", ".xx...xx.", "xx.....xx"),
    "detain": ("xxxxxxxxx", "x.x.x.x.x", "x.x.x.x.x", "x.x.x.x.x", "x.x.x.x.x", "x.x.x.x.x", "xxxxxxxxx"),
    "settle": ("....x....", "...xxx...", "..xxxxx..", ".xxxxxxx.", "..xx.xx..", "..xx.xx..", "..xx.xx.."),
    "seal": ("xxxxxxxxx", ".........", "xxxxxxxxx", ".........", "xxxxxxxxx", "....x....", "...xxx..."),
}
INK = {
    "pass": "book_cloth_verdigris",
    "refuse": "enamel_signal_red",
    "detain": "painted_wood_blue",
    "settle": "cotton_ochre",
    "seal": "flask_glass",
}


def _knob(stamp, verdict, bottom):
    def round_part(diameter, low, high, material="wood"):
        inset = (SIDE - diameter) // 2
        cylinder(stamp, inset, inset, diameter, bottom + low, bottom + high, material)

    round_part(8, 0, 8)
    if verdict == "pass":
        for low, diameter in enumerate((10, 14, 14, 14, 12, 10, 6)):
            round_part(diameter, 8 + low, 9 + low)
    elif verdict == "refuse":
        stamp.box((3, bottom + 8, 8), (21, bottom + 14, 16), "wood")
    elif verdict == "detain":
        stamp.box((6, bottom + 8, 6), (18, bottom + 17, 18), "wood")
        stamp.box((5, bottom + 11, 5), (19, bottom + 13, 19), "steel")
    elif verdict == "settle":
        for low, diameter in enumerate((20, 18, 16, 12, 10, 6, 4)):
            round_part(diameter, 8 + low, 9 + low)
    else:
        round_part(16, 8, 10, "brass")
        round_part(12, 10, 15, "brass")
        round_part(6, 15, 18, "brass")


def stamp(verdict):
    result = Volume(SIDE, 36, SIDE)
    result.box((1, 0, 1), (23, 2, 23), "stone_dark")
    result.box((2, 2, 2), (22, 11, 22), INK[verdict])
    stencil(result, MARKS[verdict], {"x": "paper"}, 1, 2, left=8, bottom=3)
    result.box((3, 11, 3), (21, 13, 21), "brass")
    _knob(result, verdict, 13)
    return result.trimmed()


def pad(verdict):
    result = Volume(32, 7, 30)
    result.box((0, 0, 0), (32, 5, 30), "tin")
    result.box((2, 2, 2), (30, 5, 28), None)
    result.box((3, 2, 3), (29, 4, 27), INK[verdict])
    stencil(result, MARKS[verdict], {"x": "paper"}, 0, 1, left=11, bottom=0)
    return result.trimmed()

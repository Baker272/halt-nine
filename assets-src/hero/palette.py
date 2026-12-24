"""Materials that only the pictures use: Board suit colours, lit windows and pale things in the fog.

They have the same fields as content/materials/voxels.json, but they are not in it, so the rules
never see them. Numbers start at 200 to stay clear of the real table.
"""

from haltvox import volume


def _entry(number, key, dark, middle, light, smoothness=30, metallic=0, glow=0):
    return {
        "id": number, "key": key, "dark": dark, "middle": middle, "light": light,
        "smoothness": smoothness, "metallic": metallic, "glow": glow,
    }


PICTURE_ONLY = [
    # Suit colours from Master 13, aged towards the dark flap they are printed on.
    _entry(200, "suit_paper", "#22465A", "#5A93B3", "#8DB9D0", 40),
    _entry(201, "suit_goods", "#54400F", "#B98A2E", "#D9B465", 40),
    _entry(202, "suit_body", "#51303F", "#A96D8C", "#C99AB2", 40),
    _entry(203, "suit_word", "#133F33", "#3B8A70", "#74B09B", 40),
    _entry(204, "suit_coin", "#5A5524", "#C4BC58", "#DDD78F", 40),
    _entry(205, "suit_soot", "#0E0E0E", "#2B2B2B", "#4A4A4A", 40),
    _entry(206, "flap_black", "#10161D", "#202A34", "#3A4753", 60),
    _entry(207, "flap_print", "#8E8A7C", "#C9C4B2", "#DAD6C8", 20),
    # Windows with someone home, seen from outside.
    _entry(210, "window_lit", "#B8791B", "#F2B84B", "#FFD27A", 60, 0, 70),
    _entry(222, "coach_window", "#B8791B", "#F2B84B", "#FFC860", 60, 0, 150),
    _entry(211, "window_dark", "#0E1620", "#1B2430", "#3C5468", 220),
    # A Hollow, far off in the Quiet.
    _entry(212, "hollow_pale", "#8FA9B5", "#DDF3F0", "#FFFFFF", 20, 0, 7),
    _entry(213, "pine_needles", "#0F1D1A", "#23403A", "#3F6153", 10),
    _entry(214, "frost", "#8FA9B5", "#D9E4E8", "#FFFFFF", 90),
    _entry(215, "painted_boards", "#141F1C", "#2F463E", "#547064", 45),
    _entry(216, "snow_trodden", "#6D8794", "#A9BCC5", "#CBD9DF", 40),
    _entry(221, "signal_lamp", "#C4512D", "#C4512D", "#FF6A3C", 200, 0, 200),
    _entry(220, "smoke", "#93A6B2", "#AFC0CA", "#CAD7DE", 5),
    _entry(217, "coal", "#0A0B0D", "#1C1E22", "#3D4148", 110),
    _entry(218, "brick", "#3A1C16", "#7A4030", "#A5644E", 20),
    _entry(219, "roof_slate", "#17202A", "#2F3E4C", "#51667A", 60),
]


def all_materials():
    """The real table with the picture's own rows after it, by key."""
    table = volume.load_materials()
    for entry in PICTURE_ONLY:
        if entry["key"] in table or entry["id"] in {row["id"] for row in table.values()}:
            raise ValueError(f"{entry['key']} is in the real table too")
    table.update({entry["key"]: entry for entry in PICTURE_ONLY})
    return table


class PictureVolume(volume.Volume):
    """A volume that may also use the picture's own materials."""

    def __init__(self, size_x, size_y, size_z):
        super().__init__(size_x, size_y, size_z)
        self._ids = {key: entry["id"] for key, entry in all_materials().items()}

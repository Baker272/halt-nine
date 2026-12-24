"""Very tall and narrow."""

from haltvox.figure import figure


def parts():
    return figure(
        leg=(6, 42), torso=(14, 30, 11), hips=(14, 8, 11), arm=(5, 34), skin="skin_deep", hair="stone_dark",
        trousers="leather_strap", boots="leather_ink", coat="velvet_plum", cuff="paper",
        shirt="paper", button="steel",
    )

"""The light that comes in from outside, by time of day.

Dawn is a pale low sun from the left, with cool air around it. Day is the snow light of the approved picture.
In the evening the last glow comes from the right, the sky is deep blue, and the desk lamp carries the room.

Colours are what a picker shows. Places are in Blender's axes: X right, Y away, Z up. The game lights all
three files with the one colour and strength of the day, so a bake divides that colour out again.
"""

from dataclasses import dataclass

COLD = "#8FB4CC"


@dataclass(frozen=True)
class Shine:
    """One light. An AREA has watts and a place, a SUN has a strength and only a way."""

    kind: str
    power: float
    colour: str
    place: tuple
    towards: tuple
    # For an AREA its two sides in metres, for a SUN how wide it stands in the sky, in degrees.
    size: tuple


@dataclass(frozen=True)
class Time:
    sky: tuple
    lights: tuple
    # The haze outside at its foot and its top, linear.
    haze: tuple
    # How bright the desk lamp is, compared with the day.
    lamp: float = 1.0
    # The cold light on the platform, compared with the day.
    night: float = 1.0


# The window, and the weak light of the room behind the player.
_PANE = ((-0.5, 0.83, 0.81), (-0.04, 0.03, 0.06), (1.0, 0.8))
_ROOM = ((-1.7, -2.2, 1.6), (0, 0, 0), (1.8, 1.8))

TIMES = {
    "dawn": Time(
        sky=("#C0AEB4", 0.08),
        lights=(
            Shine("SUN", 9.0, "#FFC08F", (-0.55, 1.0, 0.60), (0, 0, 0), (9,)),
            Shine("AREA", 32, "#B9B2C6", *_PANE),
            Shine("AREA", 40, "#BFA9A8", *_ROOM),
        ),
        haze=((0.230, 0.170, 0.160), (0.130, 0.092, 0.098)),
        lamp=0.8,
        night=1.2,
    ),
    "day": Time(
        sky=(COLD, 0.05),
        lights=(Shine("AREA", 40, COLD, *_PANE), Shine("AREA", 26, COLD, *_ROOM)),
        haze=((0.077, 0.128, 0.160), (0.018, 0.037, 0.058)),
    ),
    "evening": Time(
        sky=("#5F6E9C", 0.03),
        lights=(
            Shine("SUN", 1.3, "#E8875F", (0.70, 1.0, 0.42), (0, 0, 0), (12,)),
            Shine("AREA", 15, "#6C82B8", *_PANE),
            Shine("AREA", 20, "#6A7299", *_ROOM),
        ),
        haze=((0.036, 0.052, 0.100), (0.016, 0.018, 0.042)),
        night=0.45,
    ),
}

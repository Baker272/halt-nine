"""The list of films. A recipe returns its frames as an array of frames x height x width x 4 from 0 to 1.

Channels: how much lamp light and how much window light reaches this spot, nothing, and cover. The colour comes
from the game. The top row comes first.
"""

from dataclasses import dataclass
from typing import Callable

FILMS = {}


@dataclass(frozen=True)
class Film:
    id: str
    make: Callable
    use: str
    fps: int
    texel_mm: float
    # The texel, counted from the lower left corner, that lies on the place where the film is put.
    anchor: tuple
    loop: bool = False
    # Fade between frames instead of jumping.
    smooth: bool = False
    # Metres per second that the picture moves over its surface, right and up. The picture repeats.
    scroll: tuple = (0.0, 0.0)


def film(id, use, **facts):
    def keep(make):
        FILMS[id] = Film(id, make, use, **facts)
        return make

    return keep

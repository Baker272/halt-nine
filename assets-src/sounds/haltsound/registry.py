"""How a recipe says what it makes.

    @sound("board.count", files=16, loud=-27, vary=0, use="One tick for each flap that is counted.")
    def count(step):
        return samples

`loud` is how loud the sound sits in the finished mix. The files are stored near full scale, and
the builder works out the volume that the game has to play them at.
"""

from dataclasses import dataclass
from typing import Callable

SOUNDS = {}


@dataclass(frozen=True)
class Sound:
    id: str
    make: Callable
    files: int
    order: str
    loud: float
    vary: int
    loop: bool
    rate: int
    even: bool
    together: bool
    use: str
    looks: str

    @property
    def group(self):
        return self.id.split(".")[0]


def sound(id, *, loud, use, looks, files=1, order="any", vary=0, loop=False, rate=48000, even=True, together=False):
    """`order` is "any" for variants of one sound and "rising" for steps that go up.

    `vary` is how far the game may shift the pitch each way, in hundredths of a semitone.
    `even` gives all files of the sound the same loudness.
    `together` keeps a loop in step with others that start at the same moment.
    `looks` says what its spectrogram should show.
    """
    def add(make):
        if id in SOUNDS:
            raise ValueError(f"Two sounds are called {id}")
        SOUNDS[id] = Sound(id, make, files, order, loud, vary, loop, rate, even, together, use, looks)
        return make
    return add

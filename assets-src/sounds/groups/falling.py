"""Small hits for things that fall, one sound for each sound set in the material table.

Dozens may play at once, so they are short and light. How hard something falls is a matter of volume
and pitch in the game: heavier is louder and a little lower.
"""

import numpy as np

from haltsound.registry import sound
from haltsound.synth import (
    band, body, booth, chance, clock, convolve, dying, fade, level, noise, place, points, ring_out, samples, specks, strike,
)


def solid(name, take, lowest, count, spread, damping, tilt, touch, seconds):
    """A stiff thing hitting wood. Every take is hit at another place, so its tones weigh differently."""
    modes = [(h * (1 + 0.05 * take), a, t) for h, a, t in body(f"{name} {take}", lowest, count, spread, damping, tilt)]
    return level(strike(modes, seconds, touch))


def grit(name, seconds, per_second, low, high, fall):
    """Crumbs, fibres and flakes."""
    bits = specks(name, seconds, per_second, np.exp(-clock(seconds) / fall), 2)
    return level(band(convolve(bits, ring_out([(low * 1.5, 1, 0.0025), (high * 0.6, 0.8, 0.0012)], 0.02))[: samples(seconds)], low, high))


def puff(name, seconds, low, high, fall):
    return level(fade(band(noise(name, seconds), low, high) * dying(seconds, fall), start=0.0015))


def fall(name, looks, loud=-34):
    return sound(f"fall.{name}", files=3, loud=loud, vary=150, looks=looks,
                 use=f"Something of the sound set '{name}' lands on wood or on other things.")


@fall("leather", "A dull hit under 1 kHz, gone in 0.1 s.")
def leather(take):
    return booth(place(0.2, (0, solid("leather", take, 170, 9, 0.6, (45, 0.09), 0.9, 2.2, 0.15)), (0, 0.4 * puff(f"leather {take}", 0.06, 300, 2200, 0.012))), 0.12)


@fall("cloth", "A soft cloud under 2 kHz without a hard edge.", -38)
def cloth(take):
    return booth(place(0.2, (0, puff(f"cloth {take}", 0.14, 180, 1500, 0.028)), (0, 0.3 * solid("cloth", take, 140, 5, 0.7, (70, 0.2), 1.2, 5, 0.1))), 0.08)


@fall("metal", "A thin hard line and uneven lines above 1 kHz that ring for 0.2 s.")
def metal(take):
    return booth(place(0.32, (0, solid("metal", take, 1080, 9, 0.44, (17, 0.005), 0.5, 0.25, 0.26)),
                       (0.055 + 0.012 * take, 0.28 * solid("metal", take, 1080, 9, 0.44, (24, 0.008), 0.3, 0.2, 0.18))), 0.15)


@fall("wood", "A knock with a few lines from 350 Hz up, gone in 0.08 s.")
def wood(take):
    return booth(place(0.2, (0, solid("wood", take, 360, 9, 0.62, (42, 0.028), 0.6, 0.6, 0.14)),
                       (0.048 + 0.01 * take, 0.25 * solid("wood", take, 400, 7, 0.62, (55, 0.03), 0.6, 0.5, 0.1))), 0.15)


@fall("paper", "A flat slap and a few specks up to 7 kHz.", -36)
def paper(take):
    return booth(place(0.16, (0, puff(f"paper {take}", 0.05, 700, 7000, 0.006)), (0.004, 0.4 * grit(f"paper {take}", 0.12, 900, 1200, 7000, 0.03)),
                       (0, 0.3 * solid("paper", take, 290, 5, 0.8, (90, 0.05), 0.8, 1.2, 0.08))), 0.1)


@fall("glass", "Clean, far apart lines above 1.6 kHz that ring for 0.2 s. The purest of the set.", -37)
def glass(take):
    high = 1620 * (1 + 0.09 * take)
    tones = [(high, 1, 0.075), (high * 1.007, 0.4, 0.06), (high * 2.32, 0.6, 0.04), (high * 4.25, 0.35, 0.018)]
    return booth(place(0.3, (0, level(strike(tones, 0.26, 0.2))), (0, 0.3 * solid("glass", take, 300, 5, 0.6, (60, 0.05), 0.7, 0.8, 0.08))), 0.15)


@fall("bread", "A hollow dull knock and a trickle of crumbs.", -37)
def bread(take):
    return booth(place(0.2, (0, solid("bread", take, 230, 6, 0.6, (60, 0.10), 0.8, 1.8, 0.12)), (0.006, 0.35 * grit(f"bread {take}", 0.15, 500, 900, 5000, 0.04))), 0.1)


@fall("food", "A heavy soft slap with no lines.", -36)
def food(take):
    return booth(place(0.18, (0, solid("food", take, 190, 6, 0.55, (65, 0.12), 0.8, 3, 0.12)), (0, 0.5 * puff(f"food {take}", 0.06, 350, 1800, 0.010))), 0.08)


@fall("wet", "A slap, then one short tone that slides up from about 400 to 900 Hz.", -36)
def wet(take):
    t = clock(0.07)
    pitch = 380 + 60 * take + 7500 * t
    drop = np.sin(2 * np.pi * np.cumsum(pitch) / 48000) * points(0.07, (0, 0), (0.006, 1), (0.07, 0)) ** 1.5
    return booth(place(0.18, (0, 0.8 * puff(f"wet {take}", 0.05, 500, 4200, 0.006)), (0.018, 0.5 * drop)), 0.1)


@fall("snow", "A crunch of many specks between 500 Hz and 4 kHz, thinning out over 0.15 s.", -37)
def snow(take):
    return booth(place(0.2, (0, grit(f"snow {take}", 0.18, 4200, 500, 4000, 0.045)), (0, 0.35 * puff(f"snow {take}", 0.08, 200, 1200, 0.02))), 0.06)


@fall("stone", "A very hard short line and a low knock. Drier than metal, heavier than wood.")
def stone(take):
    return booth(place(0.18, (0, solid("stone", take, 640, 10, 0.5, (55, 0.022), 0.4, 0.3, 0.1)), (0, 0.5 * solid("ground", take, 180, 5, 0.6, (50, 0.06), 0.8, 1.2, 0.12)),
                       (0.01, 0.2 * grit(f"stone {take}", 0.12, 260, 1500, 7000, 0.04))), 0.14)


@fall("wax", "A small blunt tick around 600 Hz, the shortest of the set.", -37)
def wax(take):
    return booth(place(0.12, (0, solid("wax", take, 560, 6, 0.7, (95, 0.05), 0.7, 0.9, 0.08))), 0.1)

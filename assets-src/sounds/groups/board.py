"""The Board: a wall of small painted flaps in an oak case with brass works.

It is the lead instrument of the game. Everything that has a pitch here is in C major, like the music.
Patterns are played on chime rods, the kind that hang in a tall clock.
"""

import numpy as np

from haltsound.registry import sound
from haltsound.synth import (
    band, bandpass, body, booth, boost, chance, clock, convolve, dying, fade, hall, highpass, level, lowpass,
    noise, note, place, points, ring_out, samples, specks, strike, warm,
)

CASE = body("oak case", 142, 14, 0.42, (26, 0.035), tilt=0.7)
CARD = [(1.0, 1.0, 0.014), (2.32, 0.75, 0.010), (3.87, 0.65, 0.007), (6.15, 0.45, 0.005)]
SCALE = ["C", "D", "E", "F", "G", "A", "B"]


# Parts that several sounds share

def slap(name, hertz, seconds=0.11, hard=1.0):
    """One flap landing on the stop: a card with a pitch, a dry click, a little of the case."""
    card = strike([(hertz * r, a, t) for r, a, t in CARD], seconds, 0.35 / hard)
    click = fade(band(noise(name + " click", seconds), 1800, 7500) * dying(seconds, 0.0035), start=0.0004)
    case = strike(CASE, seconds, 1.2)
    return level(card) + 0.6 * hard * level(click) + 0.3 * level(case)


def flick(name, seconds=0.012):
    """The breath of air and the tiny tick when a flap lets go."""
    air = band(noise(name + " air", seconds), 900, 5200) * points(seconds, (0, 0.5), (seconds * 0.6, 1), (seconds, 0))
    return 0.10 * level(fade(air, start=0.0005))


def rod(name, seconds=2.2, touch=0.9, bright=1.0):
    """A chime rod hit by a leather hammer, with the faintest trace of a second rod beating against it."""
    hertz = note(name)
    long = min(1.5, 1.5 * (220 / hertz) ** 0.5)
    modes = [
        (hertz, 1.0, long), (hertz * 1.0012, 0.12, long * 0.8), (hertz * 2.01, 0.30, long * 0.6),
        (hertz * 2.76, 0.60 * bright, long * 0.38), (hertz * 5.40, 0.34 * bright, long * 0.14),
        (hertz * 8.93, 0.16 * bright, long * 0.06),
    ]
    hammer = strike(CASE, 0.12, 2.5)
    return place(seconds, (0, strike(modes, seconds, touch)), (0, 0.22 * level(hammer)))


def _along(curve, now):
    return np.interp(now, *zip(*curve))


def clatter(name, seconds, rate, low, high, loud):
    """Many flaps at once. `rate`, `low`, `high` and `loud` are (time, value) pairs along the way."""
    source = chance("clatter " + name)
    out, now = np.zeros(samples(seconds)), 0.0
    pool = {}
    while now < seconds - 0.02:
        step = int(round(12 * np.log2((_along(low, now) + (_along(high, now) - _along(low, now)) * source.random_sample()) / 220)))
        take = source.randint(3)
        if (step, take) not in pool:
            pool[step, take] = slap(f"{name} {step} {take}", 220 * 2 ** (step / 12), 0.08, 1.0)
        hit = pool[step, take] * _along(loud, now) * (0.35 + 0.65 * source.random_sample())
        start = samples(now)
        piece = hit[: len(out) - start]
        out[start:start + len(piece)] += piece
        now += (0.4 + 1.2 * source.random_sample()) / _along(rate, now)
    return out


def bronze(hertz, seconds, touch=1.2):
    """A cast bell. The ratios are those of a bell cast to ring a major third, which sounds friendly where a church bell sounds grave."""
    modes = [
        (0.5, 0.35, 1.6), (1.0, 0.8, 1.7), (1.003, 0.3, 1.5), (1.25, 0.6, 1.1), (1.5, 0.35, 0.8), (2.0, 1.0, 1.0),
        (2.007, 0.35, 0.9), (2.52, 0.3, 0.45), (3.01, 0.4, 0.4), (4.1, 0.3, 0.26), (5.35, 0.18, 0.16), (6.7, 0.12, 0.1),
    ]
    return strike([(hertz * r, a, t) for r, a, t in modes], seconds, touch)


def steam(name, seconds, shape, low=500, high=7000):
    """Wet steam through a valve: hiss with a slow flutter and a throat."""
    hiss = noise("steam " + name, seconds)
    flutter = 1 + 0.35 * level(lowpass(noise("flutter " + name, seconds), 18))
    throat = band(hiss, low, high) + 0.6 * bandpass(hiss, low * 1.9, 2.5)
    return level(throat) * flutter * points(seconds, *shape)


# The sounds

@sound("board.flap", files=24, order="rising", loud=-33, vary=15,
       use="One flap passing in the wave. Step up through the files as patterns land.",
       looks="A thin tick, then one sharp line with a short glowing foot that climbs from file to file.")
def flap(step):
    # Two octaves in half tones, from C4 to B5.
    hertz = note("C4") * 2 ** (step / 12)
    name = f"flap {step}"
    return booth(place(0.12, (0, flick(name, 0.008)), (0.007, slap(name, hertz, 0.10))), 0.18)


@sound("board.flap_land", files=4, loud=-29.5, vary=60,
       use="The last flap of a cell slapping home.",
       looks="One hard line, wider and lower than a flap, with a wooden foot that is gone after 0.15 s.")
def flap_land(take):
    name = f"land {take}"
    knock = strike(CASE, 0.2, 0.9)
    return booth(place(0.22, (0, flick(name, 0.006)), (0.005, slap(name, 262 + 9 * take, 0.16, 1.3)),
                       (0.006, 0.75 * level(knock)), (0.031 + 0.004 * take, 0.22 * slap(name + "b", 300, 0.08))), 0.25)


@sound("board.hesitate", loud=-32, vary=20,
       use="A cell that could finish a big pattern hangs for 300 ms before it settles. Over after that time.",
       looks="Six faint ticks that slow down over a thin creak, then nothing. No landing in it.")
def hesitate():
    seconds = 0.3
    ticks, now = [], 0.0
    for i in range(6):
        ticks.append((now, (0.5 - 0.045 * i) * slap(f"tremble {i}", 520 + 25 * i, 0.05, 0.8)))
        now += 0.020 + 0.0045 * i
    rub = specks("card bending", seconds, 900, points(seconds, (0, 0.2), (0.2, 1), (0.27, 0)))
    creak = convolve(rub, ring_out([(1180, 1, 0.004), (1730, 0.6, 0.003), (2650, 0.3, 0.002)], 0.03))[: samples(seconds)]
    return fade(place(seconds, *ticks) + 0.25 * level(creak), end=0.09)


@sound("board.count", files=16, order="rising", loud=-32.5,
       use="One tap for each flap that is counted. Step up through the files, and stay on the last.",
       looks="A knock with two or three clear lines that ring for 0.2 s and climb from file to file.")
def count(step):
    # Up the scale of the music (C major) for two octaves, from C4 to D6.
    name = SCALE[step % 7]
    octave = 4 + step // 7
    hertz = note(f"{name}{octave}")
    tone = strike([(hertz, 1, 0.13), (hertz * 2.76, 0.4, 0.05), (hertz * 5.4, 0.15, 0.02)], 0.45, 0.5)
    return booth(level(tone) + 0.3 * slap(f"count {step}", hertz, 0.45, 0.7), 0.2)


def chord(names, spread, seconds, thump, bright):
    parts = [(i * spread, (1.0 if i == 0 else 0.8) * rod(name, seconds - i * spread, bright=bright)) for i, name in enumerate(names)]
    return hall(place(seconds, *parts, (0, thump * level(strike(CASE, 0.3, 3)))), 0.6, 0.08)[: samples(seconds)]


@sound("board.pattern_small", loud=-26.5, vary=0, rate=24000,
       use="A Trio, a Stack or a Slant scores.",
       looks="Three rods one after the other, steady lines that fade within 1.2 s.")
def pattern_small():
    return chord(["C4", "G4", "C5"], 0.055, 1.3, 0.3, 0.8)


@sound("board.pattern_medium", loud=-25, vary=0, rate=24000,
       use="A Quad or a Clean Sheet scores.",
       looks="Five rods, more lines and lower ones than the small chord, fading within 1.8 s.")
def pattern_medium():
    return chord(["F3", "C4", "A4", "C5", "F5"], 0.050, 1.8, 0.5, 0.9)


@sound("board.pattern_large", loud=-23, vary=0, rate=24000,
       use="A Through Line or a Crossing scores.",
       looks="Eight rods from low to high over a thump, a dense ladder of lines that rings past 2 s.")
def pattern_large():
    low = strike([(note("C3"), 1, 1.1), (note("C3") * 2, 0.7, 0.9), (note("C3") * 3, 0.3, 0.5)], 2.6, 6)
    rods = chord(["C3", "G3", "C4", "E4", "G4", "C5", "E5", "G5"], 0.042, 2.6, 0.9, 1.0)
    return rods + 0.4 * level(low)


@sound("board.seal", loud=-24, vary=30,
       use="A seal in the rack takes effect: it is pressed onto the score.",
       looks="A soft press, then a round thud under 400 Hz with one short brass line above it.")
def seal():
    press = band(noise("wax", 0.05), 300, 2200) * points(0.05, (0, 0.3), (0.04, 1), (0.05, 0))
    thud = strike(body("press block", 96, 9, 0.6, (20, 0.05), tilt=0.9), 0.3, 3.5)
    handle = strike([(note("G5"), 1, 0.10), (note("G5") * 2.4, 0.4, 0.05)], 0.4, 0.8)
    return booth(place(0.5, (0, 0.12 * level(press)), (0.045, level(thud)), (0.047, 0.22 * level(handle))), 0.25)


@sound("board.multiplier", loud=-25, vary=0,
       use="A multiplying seal lands. Play it after board.seal when the score is multiplied.",
       looks="A ratchet that speeds up for 0.35 s, then a heavy thud with two rods an octave apart.")
def multiplier():
    ticks, now = [], 0.0
    for i in range(9):
        ticks.append((now, (0.18 + 0.04 * i) * slap(f"ratchet {i}", 390 * 2 ** (i / 9), 0.06, 1.2)))
        now += 0.055 - 0.0032 * i
    thud = strike(body("works", 74, 10, 0.55, (14, 0.05), tilt=0.8), 0.5, 3)
    rods = place(1.2, (0, rod("C3", 1.2)), (0.012, 0.9 * rod("C4", 1.18)), (0.024, 0.5 * rod("G4", 1.17)))
    return booth(place(1.6, *ticks, (now, 1.1 * level(thud)), (now, 0.6 * level(rods))), 0.25)


@sound("board.overload", loud=-19.5, vary=0,
       use="The score beats the Duty three times over: sparks, lamp surge, whistle.",
       looks="A clatter that gets denser and higher for 1.2 s, bright specks of sparks, then a major chord of rods under a short, round toot of a steam whistle.")
def overload():
    seconds = 3.6
    storm = clatter("storm", seconds, [(0, 14), (1.1, 70), (2.2, 40), (3.4, 5)], [(0, 260), (1.2, 520), (3.6, 300)],
                    [(0, 420), (1.2, 1500), (3.6, 600)], [(0, 0.4), (1.1, 1), (2.2, 0.6), (3.5, 0.05)])
    sparks = specks("sparks", seconds, 260, points(seconds, (0.5, 0), (1.05, 1), (1.6, 0.5), (3.0, 0.04), (3.3, 0)), 4)
    sparks = highpass(convolve(sparks, ring_out([(3100, 1, 0.0012), (5200, 0.8, 0.0008)], 0.012))[: samples(seconds)], 1500)
    t = clock(seconds)
    # Lamp filaments singing at twice the mains frequency, swelling with the surge.
    surge = sum(np.sin(2 * np.pi * 100 * k * t + k) / k ** 0.8 for k in range(1, 9))
    surge = warm(level(surge), 1.6) * points(seconds, (0, 0), (0.4, 0.2), (1.1, 1), (1.7, 0.55), (3.2, 0))
    thud = strike(body("cabinet", 58, 10, 0.55, (9, 0.05), tilt=0.8), 0.9, 4)
    out = level(storm) * 0.8 + level(sparks) * 0.22 + surge * 0.05
    out += place(seconds, (1.05, 0.6 * level(thud)), (1.05, 0.8 * level(chord(["C3", "G3", "C4", "E4", "G4", "C5"], 0.045, 2.4, 0.4, 0.9))), (1.08, 0.38 * whistle(1.5)))
    return fade(hall(out, 0.8, 0.1)[: samples(seconds)], end=0.6)


def whistle(seconds):
    """A three note steam whistle, outside and above. Each pipe blows with some breath in it."""
    push = points(seconds, (0, 0), (0.12, 0.8), (0.3, 1), (seconds - 0.55, 0.9), (seconds, 0))
    bend = points(seconds, (0, 0.98), (0.15, 1.0), (seconds - 0.4, 1.0), (seconds, 0.97))
    out = np.zeros(samples(seconds))
    for i, name in enumerate(["C4", "G4", "E5"]):
        shake = 1 + 0.004 * np.sin(2 * np.pi * (5.1 + i * 0.6) * clock(seconds) + i)
        turn = 2 * np.pi * np.cumsum(note(name) * bend * shake) / 48000
        pipe = np.sin(turn) + 0.32 * np.sin(2 * turn) + 0.16 * np.sin(3 * turn) + 0.06 * np.sin(4 * turn)
        breath = bandpass(noise(f"pipe {name}", seconds), note(name) * 2, 1.2)
        out += (pipe + 0.35 * level(breath)) * (0.85 ** i)
    return lowpass(level(out), 2200) * push


@sound("board.duty_met", loud=-21, vary=0,
       use="The Duty is met and the train may leave.",
       looks="A run of flaps upward, a thud, a bell with a tall ladder of lines, and a chord of rods below it. A breath of steam at the end.")
def duty_met():
    seconds = 3.4
    run = [(0.045 * i, 0.4 * slap(f"run {i}", note("C4") * 2 ** (i / 6), 0.08)) for i in range(7)]
    rods = [(0.33 + 0.05 * i, 0.55 * rod(name, 2.9, bright=0.8)) for i, name in enumerate(["C3", "G3", "C4", "E4", "G4"])]
    thud = strike(body("works", 74, 10, 0.55, (14, 0.05), tilt=0.8), 0.5, 3)
    air = steam("met", 1.6, [(0, 0), (0.25, 1), (0.7, 0.45), (1.6, 0)], 700, 6000)
    return hall(place(seconds, *run, (0.33, 0.8 * level(thud)), (0.33, 0.32 * level(bronze(note("C5"), 2.9))),
                      *rods, (0.95, 0.10 * air)), 0.8, 0.1)[: samples(seconds)]


@sound("board.duty_missed", loud=-24, vary=0, rate=24000,
       use="All pulls are spent and the Duty is not met.",
       looks="A few flaps going lower and slower, a soft wooden bump, and two plain rods, the second lower. A shrug, not a threat.")
def duty_missed():
    seconds = 2.2
    fall, now = [], 0.0
    for i in range(6):
        fall.append((now, (0.6 - 0.05 * i) * slap(f"drop {i}", 520 * 2 ** (-i / 8), 0.12, 0.6)))
        now += 0.06 + 0.018 * i
    bump = strike(CASE, 0.35, 3)
    return booth(place(seconds, *fall, (now, 0.6 * level(bump)), (now + 0.05, 0.8 * rod("G4", 0.9, 1.5, 0.6)),
                       (now + 0.42, 0.8 * rod("C4", 1.2, 1.5, 0.6)), (now + 0.42, 0.35 * rod("E4", 1.2, 1.5, 0.5))), 0.25)[: samples(seconds)]


@sound("lever.strain", loud=-35, vary=30, loop=True,
       use="Loops while the lever is pulled against its spring. Raise the pitch a little as it goes down.",
       looks="Eight soft wooden clicks of a pawl, evenly spaced, over a faint low rub. The end runs into the start.")
def lever_strain():
    seconds = 1.6
    # A dry joint sticks and slips: a pulse train whose speed wanders. It turns a whole number of
    # times in the loop.
    t = clock(seconds)
    turns = 88 * t / seconds + 0.9 * np.sin(2 * np.pi * t / seconds) + 0.35 * np.sin(2 * np.pi * 3 * t / seconds + 1)
    slips = np.diff(np.floor(turns), prepend=np.floor(turns[0])) > 0
    rough = 0.55 + 0.45 * chance("strain").random_sample(len(t))
    groan = convolve(slips * rough, ring_out(body("lever arm", 230, 12, 0.5, (45, 0.04), tilt=0.8), 0.2), ring=True)
    out = 0.16 * level(lowpass(groan, 1500, ring=True))
    pawl = np.zeros(len(t))
    for i in range(8):
        tick = slap(f"pawl {i}", 430 + 17 * (i % 3), 0.09, 0.7) + 0.5 * level(strike(CASE, 0.09, 1.6))
        start = samples(0.1 + i * seconds / 8)
        pawl[start:start + len(tick)] += tick
    return out + 0.6 * pawl


@sound("lever.notch", loud=-25, vary=20,
       use="The lever passes the notch and the pull counts.",
       looks="Two hard lines 14 ms apart, with a short steel ring between 1 and 4 kHz.")
def lever_notch():
    steel = strike(body("notch", 910, 9, 0.47, (30, 0.012), tilt=0.6), 0.3, 0.3)
    block = strike(CASE, 0.25, 1.0)
    return booth(place(0.35, (0, 0.5 * level(steel)), (0.014, level(steel)), (0.014, 0.9 * level(block))), 0.25)


@sound("lever.snap", loud=-23, vary=30,
       use="The lever flies back up and hits its stop.",
       looks="A short whir of ratchet teeth, a heavy line at 0.12 s, and a short spring after it.")
def lever_snap():
    teeth, now = [], 0.0
    for i in range(10):
        teeth.append((now, 0.22 * slap(f"tooth {i}", 520 + 30 * i, 0.04, 1.2)))
        now += 0.0155 - 0.0008 * i
    stop = strike(body("stop", 118, 12, 0.5, (18, 0.03), tilt=0.7), 0.4, 1.4)
    spring = ring_out([(340, 1, 0.12), (517, 0.7, 0.10), (803, 0.5, 0.08), (1240, 0.35, 0.05)], 0.5)
    return booth(place(0.7, *teeth, (now, level(stop)), (now, 0.10 * level(spring))), 0.25)

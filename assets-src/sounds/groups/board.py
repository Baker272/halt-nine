"""The Board: a wall of small painted flaps in an oak case with brass works.

It is the lead instrument of the game. Everything that has a pitch here is in D, like the music.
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
SCALE = ["D", "E", "F", "G", "A", "B", "C"]


# Parts that several sounds share

def slap(name, hertz, seconds=0.11, hard=1.0):
    """One flap landing on the stop: a card with a pitch, a dry click, a little of the case."""
    card = strike([(hertz * r, a, t) for r, a, t in CARD], seconds, 0.35 / hard)
    click = fade(band(noise(name + " click", seconds), 1800, 7500) * dying(seconds, 0.0035), start=0.0004)
    case = strike(CASE, seconds, 1.2)
    return level(card) + 0.95 * hard * level(click) + 0.3 * level(case)


def flick(name, seconds=0.012):
    """The breath of air and the tiny tick when a flap lets go."""
    air = band(noise(name + " air", seconds), 900, 5200) * points(seconds, (0, 0.5), (seconds * 0.6, 1), (seconds, 0))
    return 0.10 * level(fade(air, start=0.0005))


def rod(name, seconds=2.2, touch=0.9, bright=1.0):
    """A chime rod hit by a leather hammer, with a trace of a second rod beating against it."""
    hertz = note(name)
    long = min(1.5, 1.5 * (220 / hertz) ** 0.5)
    modes = [
        (hertz, 1.0, long), (hertz * 1.0021, 0.35, long * 0.8), (hertz * 2.01, 0.30, long * 0.6),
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
    """A cast bell. The ratios are those of a well tuned church bell, hum note to upper partials."""
    modes = [
        (0.5, 0.55, 2.6), (1.0, 0.8, 1.7), (1.003, 0.3, 1.5), (1.19, 0.75, 1.3), (1.5, 0.35, 0.8), (2.0, 1.0, 1.0),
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
    # Two octaves in half tones, from D4 to C#6.
    hertz = note("D4") * 2 ** (step / 12)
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
    # Up the scale of the music (D dorian) for two octaves, from D4 to E6.
    name = SCALE[step % 7]
    octave = 4 + step // 7 + (1 if name == "C" else 0)
    hertz = note(f"{name}{octave}")
    tone = strike([(hertz, 1, 0.13), (hertz * 2.76, 0.4, 0.05), (hertz * 5.4, 0.15, 0.02)], 0.45, 0.5)
    return booth(level(tone) + 0.3 * slap(f"count {step}", hertz, 0.45, 0.7), 0.2)


def chord(names, spread, seconds, thump, bright):
    parts = [(i * spread, (1.0 if i == 0 else 0.8) * rod(name, seconds - i * spread, bright=bright)) for i, name in enumerate(names)]
    return hall(place(seconds, *parts, (0, thump * level(strike(CASE, 0.3, 3)))), 1.0, 0.16)[: samples(seconds)]


@sound("board.pattern_small", loud=-25, vary=0, rate=24000,
       use="A Trio, a Stack or a Slant scores.",
       looks="Three rods one after the other, steady lines that fade within 1.2 s.")
def pattern_small():
    return chord(["D4", "A4", "D5"], 0.055, 1.3, 0.3, 0.8)


@sound("board.pattern_medium", loud=-23, vary=0, rate=24000,
       use="A Quad or a Clean Sheet scores.",
       looks="Five rods, more lines and lower ones than the small chord, fading within 1.8 s.")
def pattern_medium():
    return chord(["F3", "C4", "A4", "C5", "F5"], 0.050, 1.8, 0.5, 0.9)


@sound("board.pattern_large", loud=-20.5, vary=0, rate=24000,
       use="A Through Line or a Crossing scores.",
       looks="Eight rods from very low to high over a thump, a dense ladder of lines that rings past 2 s.")
def pattern_large():
    low = strike([(note("D2"), 1, 1.1), (note("D2") * 2, 0.7, 0.9), (note("D2") * 3, 0.3, 0.5)], 2.6, 6)
    rods = chord(["D3", "A3", "D4", "F#4", "A4", "D5", "F#5", "A5"], 0.042, 2.6, 0.9, 1.0)
    return rods + 0.8 * level(low)


@sound("board.seal", loud=-24, vary=30,
       use="A seal in the rack takes effect: it is pressed onto the score.",
       looks="A soft press, then a round thud under 400 Hz with one short brass line above it.")
def seal():
    press = band(noise("wax", 0.05), 300, 2200) * points(0.05, (0, 0.3), (0.04, 1), (0.05, 0))
    thud = strike(body("press block", 96, 9, 0.6, (20, 0.05), tilt=0.9), 0.3, 3.5)
    handle = strike([(note("A5"), 1, 0.10), (note("A5") * 2.4, 0.4, 0.05)], 0.4, 0.8)
    return booth(place(0.5, (0, 0.12 * level(press)), (0.045, level(thud)), (0.047, 0.22 * level(handle))), 0.25)


@sound("board.multiplier", loud=-21, vary=0,
       use="A multiplying seal lands. Play it after board.seal when the score is multiplied.",
       looks="A ratchet that speeds up for 0.35 s, then a heavy thud with two rods an octave apart.")
def multiplier():
    ticks, now = [], 0.0
    for i in range(9):
        ticks.append((now, (0.18 + 0.04 * i) * slap(f"ratchet {i}", 390 * 2 ** (i / 9), 0.06, 1.2)))
        now += 0.055 - 0.0032 * i
    thud = strike(body("works", 74, 10, 0.55, (14, 0.05), tilt=0.8), 0.5, 3)
    rods = place(1.2, (0, rod("D3", 1.2)), (0.012, 0.9 * rod("D4", 1.18)), (0.024, 0.5 * rod("A4", 1.17)))
    return booth(place(1.6, *ticks, (now, 1.1 * level(thud)), (now, 0.6 * level(rods))), 0.25)


@sound("board.overload", loud=-16, vary=0,
       use="The score beats the Duty three times over: sparks, lamp surge, whistle.",
       looks="A clatter that gets denser and higher for 1.2 s, bright specks of sparks, then the stacked level lines of a steam whistle bending up at the start and down at the end.")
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
    out = level(storm) * 0.8 + level(sparks) * 0.4 + surge * 0.16
    out += place(seconds, (1.05, 0.9 * level(thud)), (1.08, 0.75 * whistle(2.3)))
    return fade(hall(out, 1.6, 0.2)[: samples(seconds)], end=0.6)


def whistle(seconds):
    """A three note steam whistle, outside and above. Each pipe blows with some breath in it."""
    push = points(seconds, (0, 0), (0.12, 0.8), (0.3, 1), (seconds - 0.55, 0.9), (seconds, 0))
    bend = points(seconds, (0, 0.93), (0.22, 1.0), (seconds - 0.6, 1.0), (seconds, 0.90))
    out = np.zeros(samples(seconds))
    for i, name in enumerate(["D4", "A4", "F#5"]):
        shake = 1 + 0.004 * np.sin(2 * np.pi * (5.1 + i * 0.6) * clock(seconds) + i)
        turn = 2 * np.pi * np.cumsum(note(name) * bend * shake) / 48000
        pipe = np.sin(turn) + 0.32 * np.sin(2 * turn) + 0.16 * np.sin(3 * turn) + 0.06 * np.sin(4 * turn)
        breath = bandpass(noise(f"pipe {name}", seconds), note(name) * 2, 1.2)
        out += (pipe + 0.35 * level(breath)) * (0.85 ** i)
    return lowpass(level(out), 3600) * push


@sound("board.duty_met", loud=-18, vary=0,
       use="The Duty is met and the train may leave.",
       looks="A run of flaps upward, a thud, a bell with a tall ladder of lines, and a chord of rods below it. A breath of steam at the end.")
def duty_met():
    seconds = 3.4
    run = [(0.045 * i, 0.4 * slap(f"run {i}", note("D4") * 2 ** (i / 6), 0.08)) for i in range(7)]
    rods = [(0.33 + 0.05 * i, 0.55 * rod(name, 2.9, bright=0.8)) for i, name in enumerate(["D3", "A3", "D4", "F#4", "A4"])]
    thud = strike(body("works", 74, 10, 0.55, (14, 0.05), tilt=0.8), 0.5, 3)
    air = steam("met", 1.6, [(0, 0), (0.25, 1), (0.7, 0.45), (1.6, 0)], 700, 6000)
    return hall(place(seconds, *run, (0.33, 0.8 * level(thud)), (0.33, 0.55 * level(bronze(note("D5"), 2.9))),
                      *rods, (0.95, 0.10 * air)), 1.5, 0.2)[: samples(seconds)]


@sound("board.duty_missed", loud=-20.5, vary=0, rate=24000,
       use="All pulls are spent and the Duty is not met.",
       looks="Flaps falling lower and slower, then a dull thud and two rods, the second lower, that fade. Little above 2 kHz after the flaps.")
def duty_missed():
    seconds = 2.9
    fall, now = [], 0.0
    for i in range(8):
        fall.append((now, (0.6 - 0.04 * i) * slap(f"drop {i}", 460 * 2 ** (-i / 7), 0.12, 0.7)))
        now += 0.05 + 0.016 * i
    thud = lowpass(strike(body("shut", 62, 9, 0.5, (12, 0.08), tilt=1.1), 0.7, 7), 700)
    # The octave above each rod carries the tune on a phone, where the low ones are only felt.
    low = place(1.9, (0, 0.25 * rod("D3", 1.9, 3)), (0, rod("D4", 1.9, 2)),
                (0.20, 0.2 * rod("Bb2", 1.7, 3)), (0.20, 0.95 * rod("Bb3", 1.7, 2)))
    return hall(place(seconds, *fall, (now, 0.55 * level(thud)), (now + 0.02, 0.8 * level(lowpass(low, 2200)))),
                1.3, 0.2, 1200)[: samples(seconds)]


@sound("lever.strain", loud=-31, vary=30, loop=True,
       use="Loops while the lever is pulled against its spring. Raise the pitch a little as it goes down.",
       looks="An uneven low groan of close lines with a pawl ticking over it five times. The end runs into the start.")
def lever_strain():
    seconds = 1.6
    # A dry joint sticks and slips: a pulse train whose speed wanders. It turns a whole number of
    # times in the loop.
    t = clock(seconds)
    turns = 88 * t / seconds + 0.9 * np.sin(2 * np.pi * t / seconds) + 0.35 * np.sin(2 * np.pi * 3 * t / seconds + 1)
    slips = np.diff(np.floor(turns), prepend=np.floor(turns[0])) > 0
    rough = 0.55 + 0.45 * chance("strain").random_sample(len(t))
    groan = convolve(slips * rough, ring_out(body("lever arm", 230, 12, 0.5, (45, 0.04), tilt=0.8), 0.2), ring=True)
    out = 0.7 * level(lowpass(groan, 2600, ring=True))
    pawl = np.zeros(len(t))
    for i in range(5):
        tick = slap(f"pawl {i}", 610 + 17 * (i % 3), 0.09, 1.2)
        start = samples(0.1 + i * seconds / 5)
        pawl[start:start + len(tick)] += tick
    return out + 0.5 * pawl


@sound("lever.notch", loud=-25, vary=20,
       use="The lever passes the notch and the pull counts.",
       looks="Two hard lines 14 ms apart, with a short steel ring between 1 and 4 kHz.")
def lever_notch():
    steel = strike(body("notch", 910, 9, 0.47, (30, 0.012), tilt=0.6), 0.3, 0.3)
    block = strike(CASE, 0.25, 1.0)
    return booth(place(0.35, (0, 0.5 * level(steel)), (0.014, level(steel)), (0.014, 0.9 * level(block))), 0.25)


@sound("lever.snap", loud=-23, vary=30,
       use="The lever flies back up and hits its stop.",
       looks="A short whir of ratchet teeth, a heavy line at 0.12 s, and a spring that shivers after it.")
def lever_snap():
    teeth, now = [], 0.0
    for i in range(10):
        teeth.append((now, 0.22 * slap(f"tooth {i}", 520 + 30 * i, 0.04, 1.2)))
        now += 0.0155 - 0.0008 * i
    stop = strike(body("stop", 118, 12, 0.5, (18, 0.03), tilt=0.7), 0.4, 1.4)
    t = clock(0.5)
    spring = ring_out([(340, 1, 0.12), (517, 0.7, 0.10), (803, 0.5, 0.08), (1240, 0.35, 0.05)], 0.5) * (1 + 0.6 * np.sin(2 * np.pi * 23 * t))
    return booth(place(0.7, *teeth, (now, level(stop)), (now, 0.22 * level(spring))), 0.25)

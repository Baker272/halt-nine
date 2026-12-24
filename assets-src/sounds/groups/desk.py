"""Everything the hands do at the counter: stamps, paper, bags, the scale, the X-ray plate, the pry bar."""

import numpy as np

from haltsound.registry import sound
from haltsound.synth import (
    band, bandpass, body, booth, chance, clock, convolve, dying, fade, level, lowpass, noise, note, place, points,
    ring_out, samples, specks, strike, warm,
)

COUNTER = body("oak counter", 104, 14, 0.46, (24, 0.045), tilt=0.75)
BRASS = body("brass fitting", 1240, 8, 0.52, (22, 0.006), tilt=0.7)
IRON = body("iron", 420, 12, 0.48, (16, 0.012), tilt=0.6)
HIDE = body("hide", 380, 8, 0.6, (45, 0.04))
FIBRE = [(1450, 0.8, 0.0022), (2300, 1.0, 0.0016), (3900, 0.8, 0.0011), (6100, 0.5, 0.0008)]


def thud(seconds, touch):
    return level(strike(COUNTER, seconds, touch))


def firm(sound, drive=2.2):
    """A hard hit: the sharpest moment is squeezed, so the rest of it comes forward."""
    return warm(level(sound), drive)


def knock(modes, seconds, touch):
    return level(strike(modes, seconds, touch))


def rub(name, seconds, per_second, shape, low, high, grain=0.6):
    """Two surfaces sliding: a hiss with many small catches in it."""
    curve = points(seconds, *shape)
    catches = convolve(specks(name, seconds, per_second, curve), ring_out(FIBRE, 0.02))[: samples(seconds)]
    hiss = noise(name + " hiss", seconds) * curve ** 1.5
    return level(band(grain * level(catches) + (1 - grain) * level(hiss), low, high))


def creak(name, seconds, slips, modes, shape):
    """A dry joint that sticks and slips. `slips` is (time, slips per second) pairs."""
    speed = points(seconds, *slips) * (1 + 0.25 * level(lowpass(noise(name + " wander", seconds), 14)))
    turns = np.floor(np.cumsum(speed) / 48000)
    pulses = (np.diff(turns, prepend=0) > 0) * (0.4 + 0.6 * chance(name).random_sample(samples(seconds)))
    return level(convolve(pulses, ring_out(modes, 0.12))[: samples(seconds)] * points(seconds, *shape))


# Stamps

@sound("stamp.windup", loud=-34, vary=40,
       use="A stamp is lifted and drawn back.",
       looks="A small wooden tick, then a soft breath that rises for 0.25 s with a faint spring line.")
def windup():
    air = band(noise("windup", 0.3), 350, 2600) * points(0.3, (0, 0), (0.24, 1), (0.3, 0))
    spring = ring_out([(690, 1, 0.09), (1130, 0.6, 0.06)], 0.3)
    return booth(place(0.33, (0, 0.8 * knock(COUNTER, 0.12, 0.6)), (0.01, 0.3 * level(air)), (0.004, 0.18 * level(spring))), 0.2)


@sound("stamp.pass", loud=-23.5, vary=25,
       use="PASS lands: brass on wood, clean and sure.",
       looks="One hard line, a wooden foot, and two clear brass lines that ring for 0.25 s.")
def stamp_pass():
    brass = strike([(note("A5"), 1, 0.12), (note("D6"), 0.6, 0.09), (note("A5") * 2.76, 0.3, 0.04)], 0.45, 0.6)
    return booth(firm(place(0.5, (0, thud(0.4, 1.1)), (0, 0.5 * knock(BRASS, 0.2, 0.4)), (0.002, 0.30 * level(brass)))), 0.25)


@sound("stamp.refuse", loud=-26, vary=25,
       use="REFUSE lands: dry, flat and final.",
       looks="A blunt burst up to 5 kHz that is over in 0.12 s. No ringing lines.")
def stamp_refuse():
    slab = body("rubber slab", 210, 12, 0.55, (75, 0.05), tilt=0.5)
    slap = band(noise("refuse", 0.05), 500, 5000) * dying(0.05, 0.006)
    return booth(firm(place(0.3, (0, knock(slab, 0.2, 0.7)), (0, 0.8 * level(fade(slap, start=0.0004))), (0, 0.5 * thud(0.15, 1.5)))), 0.18)


@sound("stamp.detain", loud=-21.5, vary=20,
       use="DETAIN lands: iron, with a bolt sliding home behind it.",
       looks="A heavy hit with many iron lines, a short scrape, then a second smaller hit at 0.2 s.")
def stamp_detain():
    scrape = rub("bolt", 0.1, 1500, [(0, 0.3), (0.08, 1), (0.1, 0)], 700, 5000)
    return booth(firm(place(0.8, (0, thud(0.4, 1.6)), (0, 0.8 * knock(IRON, 0.5, 0.9)), (0.11, 0.18 * scrape),
                       (0.205, 0.6 * knock(IRON, 0.4, 0.5)), (0.205, 0.4 * thud(0.3, 1.0)))), 0.28)


@sound("stamp.settle", loud=-24.5, vary=25,
       use="SETTLE lands: soft, round and warm, like a door closing on a lit room.",
       looks="A soft edged low hit, then three faint level lines of a chime rod that glow for 0.7 s.")
def stamp_settle():
    glow = strike([(note("D4"), 1, 0.35), (note("A4"), 0.7, 0.3), (note("D5"), 0.6, 0.26), (note("F#5"), 0.45, 0.22)], 0.9, 3)
    return booth(place(1.0, (0, 0.7 * thud(0.4, 3.0)), (0.004, 0.75 * level(glow)), (0.0, 0.25 * knock(COUNTER, 0.2, 1.2))), 0.3)


@sound("stamp.seal", loud=-19.5, vary=10,
       use="SEAL lands: the shutter rattles down and the counter shakes. Follow it with room.bell.",
       looks="The deepest hit of the five, then a rattle of slats that speeds up and ends in a second blow at 0.65 s.")
def stamp_seal():
    deep = body("shutter", 68, 14, 0.5, (8, 0.03), tilt=0.7)
    slats, now = [], 0.12
    for i in range(14):
        slats.append((now, (0.20 + 0.018 * i) * knock(IRON, 0.1, 0.5) * (0.7 + 0.3 * chance(f"slat {i}").random_sample())))
        now += 0.056 - 0.0026 * i
    return booth(firm(place(1.6, (0, thud(0.4, 2.0)), (0, 0.7 * knock(deep, 0.6, 3)), *slats,
                       (now, knock(deep, 0.8, 2.0)), (now, 0.7 * knock(IRON, 0.6, 0.8)))), 0.3)


@sound("stamp.ink", files=2, loud=-37, vary=60,
       use="The stamp peels off the paper and leaves its ink.",
       looks="A row of tiny specks that thickens for 0.15 s and stops. Nothing below 500 Hz.")
def ink(take):
    peel = specks(f"ink {take}", 0.2, 1400, points(0.2, (0, 0.4), (0.13, 1), (0.17, 0)), 2)
    stick = convolve(peel, ring_out([(1250, 1, 0.003), (2100, 0.8, 0.002), (3300, 0.4, 0.0015)], 0.02))[: samples(0.2)]
    return booth(band(stick, 500, 6000), 0.15)


# Paper and thread

@sound("paper.slide", files=3, loud=-35, vary=80,
       use="A paper is pushed over the counter.",
       looks="A soft edged cloud between 700 Hz and 7 kHz for 0.35 s, grainy inside.")
def paper_slide(take):
    long = 0.34 + 0.05 * take
    return booth(rub(f"slide {take}", long, 5000, [(0, 0.25), (0.06, 0.8), (long * 0.6, 1), (long, 0)], 700, 7000, 0.45), 0.12)


@sound("paper.flick", files=3, loud=-33, vary=80,
       use="A paper is flicked away.",
       looks="A sharp snap up to 9 kHz and a thin tail of 0.1 s.")
def paper_flick(take):
    snap = band(noise(f"flick {take}", 0.04), 1100, 9000) * dying(0.04, 0.004)
    tail = rub(f"flick tail {take}", 0.16, 3000, [(0, 1), (0.05, 0.5), (0.16, 0)], 900, 8000, 0.7)
    sheet = strike([(330 + 25 * take, 1, 0.012), (760, 0.6, 0.008)], 0.06, 1)
    return booth(place(0.2, (0, level(fade(snap, start=0.0005))), (0, 0.5 * level(sheet)), (0.008, 0.45 * tail)), 0.15)


@sound("paper.stack", files=3, loud=-32, vary=60,
       use="Papers are tapped into a stack.",
       looks="A brush of paper with two dull taps, the second one harder.")
def paper_stack(take):
    brush = rub(f"stack {take}", 0.12, 4000, [(0, 0.4), (0.07, 1), (0.12, 0)], 800, 6500)
    tap = lowpass(thud(0.12, 1.8), 1500)
    edge = level(band(noise(f"edge {take}", 0.02), 900, 5000) * dying(0.02, 0.003))
    return booth(place(0.34, (0, 0.35 * brush), (0.075, 0.5 * tap), (0.075, 0.3 * edge),
                       (0.18 + 0.012 * take, 0.9 * tap), (0.18 + 0.012 * take, 0.5 * edge)), 0.15)


@sound("thread.link", loud=-31, vary=40,
       use="A thread is pulled tight between two facts.",
       looks="A short scratch, then a plucked string: a ladder of even lines on 294 Hz that fades in 0.4 s.")
def thread_link():
    hertz = note("D4")
    t = clock(0.6)
    pluck = sum(np.sin(np.pi * k * 0.21) / k * np.exp(-t * (6 + 2.5 * k)) * np.sin(2 * np.pi * hertz * k * t * (1 + 0.0004 * k * k))
                for k in range(1, 14))
    scratch = rub("thread", 0.09, 2600, [(0, 0.4), (0.07, 1), (0.09, 0)], 1200, 7000, 0.8)
    return booth(place(0.7, (0, 0.18 * scratch), (0.085, level(fade(pluck, start=0.001, end=0.2)))), 0.25)


# Bags

@sound("bag.latch", files=2, loud=-28, vary=50,
       use="One latch flicks open. Two files, for the left and the right one.",
       looks="A tick, a gap of 25 ms, then a bright click with brass lines above 1 kHz.")
def latch(take):
    shift = 1 + 0.07 * take
    spring = strike([(h * shift, a, t) for h, a, t in BRASS], 0.25, 0.25)
    return booth(place(0.3, (0, 0.45 * knock(BRASS, 0.05, 0.3)), (0.025, level(spring)), (0.026, 0.5 * thud(0.12, 0.8)),
                       (0.052, 0.25 * level(spring))), 0.2)


@sound("bag.set_light", files=2, loud=-28, vary=60,
       use="A light bag is set down.",
       looks="A soft hit, a little leather rustle, one small second touch.")
def set_light(take):
    rustle = rub(f"light {take}", 0.2, 900, [(0, 1), (0.2, 0)], 300, 2800, 0.6)
    return booth(place(0.4, (0, thud(0.25, 2.6)), (0, 0.4 * rustle), (0.085 + 0.02 * take, 0.4 * thud(0.2, 1.8))), 0.2)


@sound("bag.set_heavy", files=2, loud=-22, vary=40,
       use="A heavy bag lands and the counter feels it. Mix with bag.set_light by the real weight.",
       looks="A much deeper and longer hit than the light one, a creak of leather, loose things rattling for 0.4 s.")
def set_heavy(take):
    deep = body("loaded bag", 62, 12, 0.5, (11, 0.05), tilt=0.8)
    source = chance(f"rattle {take}")
    rattle = [(0.05 + 0.33 * source.random_sample(), 0.10 * source.random_sample() * knock(IRON, 0.08, 0.5)) for _ in range(7)]
    leather = creak(f"heavy {take}", 0.45, [(0, 90), (0.45, 45)], body("hide", 380, 8, 0.6, (90, 0.04)), [(0, 0.3), (0.12, 1), (0.45, 0)])
    return booth(firm(place(0.8, (0, 0.7 * knock(deep, 0.6, 4.0)), (0, 0.9 * thud(0.4, 1.2)), (0, 0.5 * knock(HIDE, 0.2, 1.2)), (0.06, 0.14 * leather),
                       (0.10 + 0.015 * take, 0.35 * thud(0.3, 2.5)), *rattle)), 0.25)


@sound("bag.open", loud=-27, vary=40,
       use="The front of the bag swings open and comes to rest on the counter.",
       looks="A creak that slows down for 0.45 s with a rustle over it, a soft hit at 0.5 s and one small bounce.")
def bag_open():
    hinge = creak("hinge", 0.5, [(0, 130), (0.5, 55)], body("hide", 520, 8, 0.55, (70, 0.03)), [(0, 0.4), (0.2, 1), (0.48, 0)])
    cloth = rub("lining", 0.5, 1800, [(0, 0.3), (0.3, 1), (0.5, 0)], 400, 4500)
    return booth(place(1.0, (0, 0.35 * hinge), (0, 0.28 * cloth), (0.5, thud(0.35, 2.4)), (0.63, 0.3 * thud(0.3, 1.8))), 0.22)


# Scale

@sound("scale.sink", loud=-29, vary=30,
       use="The plate of the scale goes down under a weight.",
       looks="A soft touch, then a sliding groan that falls over 0.5 s with spring lines around 300 Hz.")
def scale_sink():
    t = clock(0.7)
    coil = ring_out([(212, 1, 0.3), (318, 0.8, 0.24), (547, 0.5, 0.15), (905, 0.3, 0.09)], 0.7) * (1 + 0.5 * np.sin(2 * np.pi * 9 * t))
    slide = creak("rack", 0.5, [(0, 170), (0.5, 60)], IRON[:8], [(0, 0.3), (0.1, 1), (0.5, 0)])
    return booth(place(0.8, (0, 0.6 * thud(0.3, 2.5)), (0.01, 0.4 * level(fade(coil, start=0.01, end=0.25))), (0.02, 0.28 * slide)), 0.22)


@sound("scale.settle", loud=-32, vary=30,
       use="The needle swings past, comes back and rests.",
       looks="Five small brass ticks, each softer and later than the last, over a fading spring.")
def scale_settle():
    ticks, now = [], 0.0
    for i in range(5):
        ticks.append((now, 0.72 ** i * knock(BRASS, 0.12, 0.45)))
        now += 0.085 + 0.022 * i
    spring = ring_out([(318, 1, 0.22), (547, 0.5, 0.14)], 0.8)
    return booth(place(0.8, *ticks, (0, 0.25 * level(fade(spring, end=0.3)))), 0.22)


# X-ray plate and pry bar

@sound("plate.slide", loud=-29, vary=30,
       use="The X-ray plate slides under the bag on its rails.",
       looks="A steady metal hiss for 0.6 s with small regular ticks of rollers.")
def plate_slide():
    rail = rub("rail", 0.65, 2600, [(0, 0.3), (0.1, 0.9), (0.5, 1), (0.65, 0)], 450, 5200, 0.5)
    rollers = [(0.02 + 0.078 * i, 0.2 * knock(IRON, 0.07, 0.6)) for i in range(8)]
    return booth(place(0.7, (0, 0.5 * rail), *rollers), 0.2)


@sound("plate.clunk", loud=-24, vary=20,
       use="The plate reaches its place.",
       looks="A double hit 30 ms apart, iron lines over a deep foot.")
def plate_clunk():
    return booth(firm(place(0.6, (0, 0.5 * knock(IRON, 0.2, 0.7)), (0.03, knock(IRON, 0.45, 1.1)), (0.03, thud(0.4, 1.8)))), 0.25)


@sound("plate.hum", loud=-36, vary=0, loop=True, rate=16000,
       use="Loops while the plate is lit. Bring it up slowly.",
       looks="Level lines 100 Hz apart that swell slowly together. Same at the end as at the start.")
def plate_hum():
    t = clock(2.0)
    out = np.zeros(len(t))
    for k, loud in enumerate((0.8, 1.0, 0.55, 0.7, 0.3, 0.35, 0.16, 0.2, 0.08, 0.1), start=1):
        out += loud * np.sin(2 * np.pi * 100 * k * t + k * k) * (1 + 0.22 * np.sin(2 * np.pi * (0.5 + 0.5 * (k % 3)) * t + k))
    return level(out) + 0.05 * level(band(noise("coil", 2.0), 900, 3500, ring=True))


@sound("pry.bar", files=3, loud=-24, vary=50,
       use="The pry bar opens a wall: the strain, then the break.",
       looks="A bite, a creak that slows down for 0.3 s, then a bright crack with splinters for 0.2 s after it.")
def pry(take):
    long = 0.28 + 0.04 * take
    panel = body(f"panel {take}", 300, 12, 0.55, (30, 0.03), tilt=0.5)
    strain = creak(f"pry {take}", long, [(0, 120), (long, 38)], panel, [(0, 0.35), (long * 0.9, 1), (long, 0.6)])
    splinters = convolve(specks(f"splinters {take}", 0.3, 420, points(0.3, (0, 1), (0.3, 0)), 2), ring_out(panel, 0.05))[: samples(0.3)]
    crack = band(noise(f"crack {take}", 0.06), 700, 8000) * dying(0.06, 0.007)
    return booth(firm(place(long + 0.5, (0, 0.2 * knock(panel, 0.1, 0.6)), (0, 0.4 * strain), (long, knock(panel, 0.3, 0.4)), (long, 0.8 * level(fade(crack, start=0.0004))),
                       (long, 0.6 * thud(0.3, 1.2)), (long + 0.02, 0.4 * level(fade(splinters, end=0.1))))), 0.22)

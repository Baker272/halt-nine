"""What the booth sounds like when nobody moves, and the trains that come through."""

import numpy as np

from groups.board import bronze, steam
from haltsound.registry import sound
from haltsound.synth import (
    band, bandpass, body, booth, chance, clock, convolve, fade, hall, highpass, level, lowpass, noise, place, place_ring,
    points, ring_out, samples, specks, strike,
)

JOINT = body("rail joint", 92, 12, 0.6, (14, 0.035), tilt=0.5)
COUPLING = body("coupling", 260, 12, 0.5, (11, 0.012), tilt=0.5)


def drift(name, seconds, waves=5, low=0.0):
    """A slow, uneven swell between `low` and 1 that ends where it began."""
    source, t = chance("drift " + name), clock(seconds)
    curve = sum(np.sin(2 * np.pi * ((k + 1) * t / seconds + source.random_sample())) / (k + 1) ** 0.6 for k in range(waves))
    curve = (curve - curve.min()) / (curve.max() - curve.min())
    return low + (1 - low) * curve


@sound("room.rail", loud=-38, loop=True, rate=16000,
       use="A train somewhere far down the Line. Always there, very quiet.",
       looks="A low murmur under 1 kHz with eight soft double beats, evenly spaced.")
def rail():
    seconds = 10.0
    murmur = band(noise("murmur", seconds), 90, 520, ring=True) * drift("murmur", seconds, 4, 0.55)
    beats = np.zeros(samples(seconds))
    for i in range(8):
        for late, loud in ((0, 1), (0.13, 0.8), (0.42, 0.75), (0.55, 0.6)):
            place_ring(beats, i * 1.25 + late, loud * strike(JOINT, 0.4, 2.5))
    far = hall(0.28 * level(murmur) + level(beats), 1.8, 0.35, 900, ring=True)
    return lowpass(far, 1000, ring=True)


@sound("room.wind", loud=-37, loop=True, rate=16000,
       use="Wind around the booth. Louder when the fog is near or the shutter is up.",
       looks="A slow moving cloud from 150 Hz to 3 kHz, with a thin whistle near 700 Hz that comes and goes.")
def wind():
    seconds, name = 12.0, "wind"
    out = np.zeros(samples(seconds))
    for i, (hertz, loud) in enumerate(((190, 1.0), (340, 0.9), (620, 0.6), (1150, 0.35), (2300, 0.16))):
        gusts = drift(f"gust {i // 2}", seconds, 6, 0.15) ** (1 + 0.3 * i)
        out += loud * gusts * level(bandpass(noise(f"{name} {i}", seconds), hertz, 1.1, ring=True))
    for hertz, loud in ((655, 0.20), (742, 0.13)):
        gap = bandpass(bandpass(noise(f"gap {hertz}", seconds), hertz, 22, ring=True), hertz, 22, ring=True)
        out += loud * level(gap) * drift(f"gap {hertz}", seconds, 4) ** 3
    return out


@sound("room.stove", loud=-38, loop=True, rate=24000,
       use="The stove in the booth. The warm floor under everything.",
       looks="A dark glow under 400 Hz with scattered thin specks and about ten bigger pops.")
def stove():
    seconds = 8.0
    roar = band(noise("roar", seconds), 70, 420, ring=True) * (0.7 + 0.3 * drift("roar", seconds, 40))
    crackle = specks("crackle", seconds, 26, drift("crackle", seconds, 7, 0.25), 3.5)
    crackle = convolve(crackle, ring_out([(1700, 1, 0.0018), (2900, 0.8, 0.0012), (5200, 0.5, 0.0007)], 0.015), ring=True)
    pops, source = np.zeros(samples(seconds)), chance("pops")
    for i in range(10):
        log = strike(body(f"log {i}", 420, 7, 0.7, (70, 0.04), tilt=0.5), 0.08, 0.35)
        place_ring(pops, seconds * source.random_sample(), (0.25 + 0.75 * source.random_sample() ** 2) * level(log))
    return booth(level(roar) * 0.32 + level(crackle) * 0.8 + pops * 0.8, 0.25, ring=True)


@sound("room.lamp", loud=-46, loop=True, rate=16000,
       use="The lamp on the counter. Only heard when everything else is still.",
       looks="Faint level lines 100 Hz apart up to 2 kHz, and a haze of fizz above them.")
def lamp():
    t = clock(2.0)
    lines = sum(np.sin(2 * np.pi * 100 * k * t + 1.7 * k) / k ** 0.7 * (1 + 0.15 * np.sin(2 * np.pi * (k % 3 + 1) / 2 * t + k)) for k in range(1, 20))
    fizz = band(noise("fizz", 2.0), 2500, 6500, ring=True) * (0.6 + 0.4 * np.sin(2 * np.pi * 100 * t))
    return level(lines) + 0.12 * level(fizz)


def chuffs(name, seconds, beats):
    """The breath of a steam engine. `beats` is a list of (time, loudness)."""
    parts = []
    for i, (at, loud) in enumerate(beats):
        puff = noise(f"{name} {i}", 0.34) * points(0.34, (0, 0), (0.02, 1), (0.10, 0.5), (0.34, 0))
        # Every fourth breath is heavier, once for each turn of the wheels.
        puff = level(band(puff, 130, 1500)) + 0.4 * level(band(puff, 1500, 5000))
        parts.append((at, loud * (1.0 if i % 4 == 0 else 0.72) * puff))
    return place(seconds, *parts)


def rolling(name, seconds, joints, swell):
    """Weight on rails: a rumble, and pairs of wheels crossing the joints."""
    rumble = level(band(noise("rolling " + name, seconds), 45, 380)) * points(seconds, *swell)
    hits = place(seconds, *[(at + late, loud * strike(JOINT, 0.35, 1.6)) for at, loud in joints for late in (0, 0.11)])
    return 0.7 * rumble + 0.8 * level(hits)


@sound("train.arriving", loud=-20, vary=0, rate=24000,
       use="The train pulls in and stops. It comes to rest at 6.4 s, so shake the booth until then.",
       looks="A rumble that grows, breaths of steam that get further apart, a thin wavering brake from 4 s, a clank at 6.4 s and a long sigh of steam.")
def arriving():
    seconds, stop = 8.0, 6.4
    beats, joints, now, gap = [], [], 0.0, 0.27
    while now < stop - 0.5:
        beats.append((now, 0.25 + 0.75 * min(1, now / 3.5)))
        now += gap
        gap *= 1.055
    now, gap = 0.2, 0.62
    while now < stop - 0.4:
        joints.append((now, 0.3 + 0.7 * min(1, now / 4)))
        now += gap
        gap *= 1.13
    t = clock(seconds)
    grip = points(seconds, (3.8, 0), (4.8, 1), (6.0, 0.8), (6.4, 0))
    brake = np.zeros(len(t))
    for hertz, loud in ((1310, 1.0), (1968, 0.5), (2630, 0.22)):
        waver = 1 - 0.045 * points(seconds, (4, 0), (6.4, 1)) + 0.003 * level(lowpass(noise(f"brake {hertz}", seconds), 11))
        brake += loud * np.sin(2 * np.pi * np.cumsum(hertz * waver) / 48000)
    brake = level(brake * grip * (0.7 + 0.3 * level(lowpass(noise("grip", seconds), 30))))
    clank = [(stop + 0.13 * i, 0.55 ** i * 0.8 * level(strike(COUPLING, 0.6, 1.2))) for i in range(3)]
    sigh = steam("arrive", 1.55, [(0, 0), (0.15, 1), (0.5, 0.5), (1.55, 0)], 450, 6500)
    out = 0.9 * chuffs("arrive", seconds, beats) + rolling("arrive", seconds, joints, [(0, 0.12), (4.2, 1), (6.0, 0.6), (6.5, 0)])
    out += 0.11 * brake + place(seconds, *clank, (stop + 0.02, 0.42 * sigh))
    return fade(hall(out, 1.4, 0.22)[: samples(seconds)], start=0.004, end=0.5)


@sound("train.leaving", loud=-20, vary=0, rate=24000,
       use="The train pulls out. The couplings go tight at 0.9 s, then it gathers speed and is gone.",
       looks="A burst of steam, a run of clanks, then breaths that start slow, come closer together and sink away into a dull rumble.")
def leaving():
    seconds = 8.5
    beats, joints, now, gap = [], [], 0.85, 0.72
    while now < seconds - 0.5:
        beats.append((now, float(np.interp(now, [0.8, 2, 4.5, 8.5], [0.9, 1, 0.6, 0.05]))))
        now += gap
        gap = max(0.20, gap * 0.885)
    now, gap = 2.2, 1.0
    while now < seconds - 0.5:
        joints.append((now, float(np.interp(now, [2, 4.5, 8.5], [0.8, 0.8, 0.08]))))
        now += gap
        gap = max(0.42, gap * 0.84)
    clanks = [(0.9 + 0.105 * i, 0.75 * 0.8 ** i * level(strike(COUPLING, 0.5, 1.0))) for i in range(6)]
    burst = steam("leave", 1.3, [(0, 0.3), (0.08, 1), (0.7, 0.6), (1.3, 0)], 450, 6500)
    out = chuffs("leave", seconds, beats) + rolling("leave", seconds, joints, [(0, 0), (1.0, 0.1), (3.5, 1), (8.5, 0.05)])
    out += place(seconds, *clanks, (0, 0.45 * burst))
    # The further away it is, the duller it gets.
    away = points(seconds, (0, 0), (3.5, 0), (8, 1))
    out = out * (1 - away) + lowpass(out, 480) * away
    return fade(hall(out, 1.6, 0.25)[: samples(seconds)], start=0.004, end=1.0)


@sound("train.steam", files=2, loud=-29, vary=80, rate=24000,
       use="A short sigh of steam past the window.",
       looks="A cloud from 500 Hz to 7 kHz that starts firm, flutters and thins out within 1.2 s.")
def train_steam(take):
    return hall(steam(f"sigh {take}", 0.9 + 0.25 * take, [(0, 0.4), (0.05, 1), (0.3, 0.55), (0.9 + 0.25 * take, 0)], 550, 7000), 0.6, 0.12)


@sound("room.bell", loud=-22, vary=0, rate=24000,
       use="The station bell: a train is due, a shift begins, or SEAL was used.",
       looks="One hard strike and a tall ladder of level lines. The high ones fade first, the lowest is left at 3 s.")
def bell():
    clapper = highpass(strike(COUPLING, 0.1, 0.4), 700)
    return hall(place(3.0, (0, level(bronze(622.25, 3.0, 0.7))), (0, 0.15 * level(clapper))), 1.3, 0.15)[: samples(3.0)]

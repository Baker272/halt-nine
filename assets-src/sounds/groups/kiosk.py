"""The Kiosk at Dusk: the shutter comes down, the trolley rolls up, coins and seals move on felt.

Everything is wood, felt and old brass, and nothing has a hard front. Most of it is stored at 16 or
24 kHz: it is dull by nature, and the package has little room left.
"""

from haltsound.registry import sound
from haltsound.synth import (
    band, body, booth, chance, dying, fade, level, noise, note, place, points, ring_out, strike,
)
from groups.desk import BRASS, COUNTER, IRON, firm, knock, rub, thud

# A small brass token. Low and short for a coin, so that it chinks and does not ping.
TOKEN = [(1180, 1.0, 0.040), (1870, 0.7, 0.030), (2540, 0.45, 0.020), (3720, 0.18, 0.010)]
SLAT = body("kiosk slat", 190, 10, 0.55, (48, 0.04), tilt=0.8)


def felt(name, seconds=0.07, fall=0.014):
    """The soft pat of something meeting cloth."""
    return level(fade(band(noise(name, seconds), 180, 1400) * dying(seconds, fall), start=0.002))


def token(shift, touch=0.45):
    return level(strike([(h * shift, a, t) for h, a, t in TOKEN], 0.14, touch))


@sound("kiosk.coin", files=3, loud=-31, vary=70, rate=24000,
       use="One Scrip is set on a stack.",
       looks="Two soft chinks 30 ms apart with a few lines from 1.2 to 2.5 kHz, gone within 0.15 s. Little above 4 kHz.")
def coin(take):
    shift = 1 + 0.055 * take
    return booth(place(0.2, (0, 0.6 * token(shift)), (0.028 + 0.006 * take, 0.35 * token(shift * 1.11, 0.6)),
                       (0, 0.45 * felt(f"coin {take}"))), 0.16)


@sound("kiosk.coins_slide", loud=-31, vary=40, rate=24000,
       use="A stack of Scrip slides over the felt: buying, or selling the other way.",
       looks="A low brushing for 0.35 s with small chinks scattered in it and a last soft one at the end.")
def coins_slide():
    brush = rub("coins on felt", 0.36, 1800, [(0, 0.2), (0.08, 1), (0.26, 0.8), (0.36, 0)], 250, 2600, 0.5)
    source = chance("sliding coins")
    chinks = [(0.04 + 0.055 * i, (0.18 + 0.14 * source.random_sample()) * token(1 + 0.12 * source.random_sample(), 0.6))
              for i in range(5)]
    return booth(place(0.46, (0, 0.55 * brush), *chinks, (0.34, 0.4 * token(1.04))), 0.16)


@sound("kiosk.press", loud=-25, vary=30, rate=24000,
       use="A press is worked: the arm comes down, stamps the flap and lifts again.",
       looks="A small iron tick, a low rub for 0.2 s, one round heavy hit at 0.22 s and a light tick as the arm comes back.")
def press():
    arm = rub("press arm", 0.2, 900, [(0, 0.2), (0.16, 1), (0.2, 0)], 200, 1800, 0.5)
    die = body("press die", 112, 10, 0.55, (26, 0.045), tilt=0.9)
    return booth(firm(place(0.62, (0, 0.16 * knock(IRON, 0.08, 1.0)), (0.01, 0.16 * arm), (0.22, knock(die, 0.3, 3.0)),
                            (0.22, 0.6 * thud(0.25, 2.4)), (0.222, 0.2 * knock(IRON, 0.2, 1.4)),
                            (0.43, 0.14 * knock(BRASS, 0.08, 0.8)))), 0.2)


@sound("kiosk.trolley", loud=-30, vary=20, rate=16000,
       use="The Kiosk trolley rolls up to the counter. It comes to rest at 1.1 s.",
       looks="A low rumble with soft wheel knocks that grow slower, then one gentle bump at 1.1 s.")
def trolley():
    seconds = 1.45
    rumble = level(band(noise("trolley wheels", 1.15), 90, 600)) * points(1.15, (0, 0), (0.15, 0.7), (0.7, 1), (1.15, 0))
    wheels, now, gap = [], 0.05, 0.095
    while now < 1.0:
        wheels.append((now, (0.20 + 0.10 * (len(wheels) % 2)) * knock(SLAT, 0.07, 2.2)))
        now += gap
        gap *= 1.11
    jingle = [(1.12, 0.07 * token(0.93, 0.8)), (1.17, 0.04 * token(1.12, 0.8))]
    return booth(place(seconds, (0, 0.35 * rumble), *wheels, (1.1, 0.7 * thud(0.3, 3.2)), *jingle), 0.2)


@sound("kiosk.seal_felt", files=2, loud=-32, vary=60, rate=16000,
       use="A seal is laid on the felt tray or set into the rack.",
       looks="A muffled pat under 1.5 kHz with a small wooden foot. No ringing lines.")
def seal_felt(take):
    block = body(f"seal block {take}", 260 + 24 * take, 7, 0.6, (70, 0.08), tilt=1.0)
    return booth(place(0.18, (0, 0.7 * knock(block, 0.12, 3.0)), (0, 0.6 * felt(f"seal {take}", 0.09, 0.018))), 0.12)


def slats(name, times, loud):
    """The wooden slats of the shutter knocking over the top of the window, one after another."""
    source = chance(name)
    return [(at, loud(i) * (0.8 + 0.2 * source.random_sample()) * knock(SLAT, 0.09, 1.8)) for i, at in enumerate(times)]


@sound("kiosk.shutter_down", loud=-25, vary=0, rate=16000,
       use="The shutter of the window comes down at Dusk. It lands at 0.85 s.",
       looks="Soft wooden knocks that come closer together over a low rub, then one round landing at 0.85 s.")
def shutter_down():
    times, now, gap = [], 0.0, 0.105
    while now < 0.8:
        times.append(now)
        now += gap
        gap = max(0.045, gap * 0.9)
    run = rub("shutter down", 0.85, 700, [(0, 0.2), (0.6, 1), (0.85, 0.3)], 150, 1500, 0.6)
    return booth(place(1.2, *slats("down", times, lambda i: 0.20 + 0.012 * i), (0, 0.18 * run),
                       (0.85, knock(COUNTER, 0.3, 4.0)), (0.85, 0.5 * thud(0.3, 3.0))), 0.22)


@sound("kiosk.shutter_up", loud=-27, vary=0, rate=16000,
       use="The shutter goes up again when the Kiosk closes. It stops at 0.7 s.",
       looks="Knocks that start close together and grow lighter over a low rub, then a small catch at 0.7 s.")
def shutter_up():
    times = [0.0, 0.07, 0.13, 0.19, 0.255, 0.33, 0.41, 0.50, 0.595]
    run = rub("shutter up", 0.7, 700, [(0, 0.8), (0.4, 0.6), (0.7, 0)], 180, 1700, 0.6)
    catch = level(ring_out([(note("C4"), 1, 0.06), (note("G4"), 0.5, 0.04)], 0.2))
    return booth(place(0.95, *slats("up", times, lambda i: 0.45 - 0.025 * i), (0, 0.2 * run),
                       (0.7, 0.5 * knock(COUNTER, 0.2, 2.5)), (0.702, 0.12 * fade(catch, start=0.003))), 0.22)

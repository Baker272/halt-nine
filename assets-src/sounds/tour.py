"""Puts every group of sounds into one listening tour.

    python3 assets-src/sounds/tour.py OUT.mp3                   needs ffmpeg, prints the list of what plays when
    python3 assets-src/sounds/tour.py OUT.mp3 --before FOLDER   plays old and new versions of sounds in pairs

    python3 assets-src/sounds/tour.py OUT.mp3 --kiosk           only the Kiosk sounds, a short clip

FOLDER is an older copy of the HaltSounds folder.

It plays the built files at the volumes from sounds.json, so it is the mix of the game. The sounds
that run on are far quieter than the rest there, and the tour lifts them so they can be judged.
"""

import argparse
import json
import subprocess
from pathlib import Path

import numpy as np

import build
from haltsound import files, synth

LIFT = 10 ** (7 / 20)
BED = 0.7
PAIRS = [("board.flap_land", "A flap landing, four times"), ("lever.snap", "Lever snaps back"), ("lever.strain", "Lever strains"),
         ("stamp.refuse", "REFUSE stamp"), ("stamp.seal", "SEAL stamp"), ("bag.open", "Bag opens"), ("pry.bar", "Pry bar"),
         ("board.overload", "Overload"), ("board.duty_missed", "Duty missed"), ("train.arriving", "Train brakes"), ("music", "Music")]
FALLS = ["leather", "cloth", "metal", "wood", "paper", "glass", "bread", "food", "wet", "snow", "stone", "wax"]


class Tour:
    def __init__(self, seconds, folder=build.CLIPS):
        self.folder = folder
        self.out = np.zeros(synth.samples(seconds))
        self.list = {entry["id"]: entry for entry in json.loads((folder / "sounds.json").read_text(encoding="utf-8"))["sounds"]}
        self.chance = synth.chance("tour")
        self.notes = []

    def note(self, at, text):
        self.notes.append((at, text))

    def load(self, id, file):
        entry = self.list[id]
        rate, whole = files.from_wav((self.folder / f"{entry['files'][file % len(entry['files'])]}.wav").read_bytes())
        take, step = whole / 32768, synth.RATE // rate
        if step > 1:
            size = len(take)
            take = np.fft.irfft(np.fft.rfft(take), size * step) * step
        return take * entry["volume"] / 100

    def play(self, id, at, file=0, gain=1.0):
        take = self.load(id, file)
        cents = self.list[id]["vary_cents"] * (2 * self.chance.random_sample() - 1)
        take = np.interp(np.arange(0, len(take) - 1, 2 ** (cents / 1200)), np.arange(len(take)), take)
        self._add(at, take * gain)

    def hold(self, id, at, seconds, fade=0.3, gain=1.0):
        """A loop, faded in and out. Longer than the file means it runs over its joint."""
        take = self.load(id, 0)
        self._add(at, synth.fade(np.resize(take, synth.samples(seconds)), fade, fade) * gain)

    def _add(self, at, take):
        start = synth.samples(at)
        take = take[: len(self.out) - start]
        self.out[start:start + len(take)] += take


def record():
    tour = Tour(95)
    play, hold, note = tour.play, tour.hold, tour.note
    # The booth itself, at the level it has in the game, so the sounds sit in a room.
    hold("room.stove", 0, 58, 1.0, BED)
    hold("music.harmonium", 26, 20, 2.0, BED)
    hold("music.strings", 26, 20, 2.0, BED)

    note(0, "Board: the lever strains, passes its notch and snaps back")
    hold("lever.strain", 0, 1.3, 0.1)
    play("lever.notch", 1.3)
    play("lever.snap", 1.5)
    note(2.0, "The flap wave, rising")
    for i in range(48):
        play("board.flap", 2.0 + i * 0.042, file=i // 2)
    for i in range(14):
        play("board.flap_land", 2.25 + i * 0.14, file=i)
    note(4.2, "One cell hesitates, then lands")
    play("board.hesitate", 4.2)
    play("board.flap_land", 4.5, file=1, gain=1.3)
    note(5.1, "Count-up")
    for i in range(16):
        play("board.count", 5.1 + i * 0.13, file=i)
    note(7.5, "Small, medium and large pattern")
    play("board.pattern_small", 7.5)
    play("board.pattern_medium", 8.9)
    play("board.pattern_large", 10.8)
    note(13.4, "A seal, then a multiplier")
    play("board.seal", 13.4)
    play("board.multiplier", 14.0)
    note(15.8, "Overload: sparks, lamp surge, whistle")
    play("board.overload", 15.8)
    note(19.6, "Duty met")
    play("board.duty_met", 19.6)
    note(23.1, "Duty missed")
    play("board.duty_missed", 23.1)

    note(26.4, "Desk: paper slides, flicks and stacks, then a thread is pulled tight")
    for id, at in (("paper.slide", 26.4), ("paper.flick", 27.0), ("paper.stack", 27.4), ("thread.link", 28.0)):
        play(id, at)
    note(28.9, "A light bag, a heavy bag, two latches, the bag opens")
    for id, at in (("bag.set_light", 28.9), ("bag.set_heavy", 29.6), ("bag.latch", 30.5), ("bag.open", 31.2)):
        play(id, at)
    play("bag.latch", 30.8, file=1)
    note(32.3, "The scale sinks and settles")
    play("scale.sink", 32.3)
    play("scale.settle", 33.0)
    note(34.0, "The X-ray plate slides in, clunks home and hums")
    play("plate.slide", 34.0)
    play("plate.clunk", 34.65)
    hold("plate.hum", 34.8, 2.6, 0.4, LIFT)
    note(37.5, "Pry bar")
    play("pry.bar", 37.5, file=1)
    note(38.5, "The five stamps: PASS, REFUSE, DETAIN, SETTLE, SEAL")
    for i, name in enumerate(("pass", "refuse", "detain", "settle", "seal")):
        at = 38.5 + 1.35 * i
        play("stamp.windup", at)
        play(f"stamp.{name}", at + 0.36)
        play("stamp.ink", at + 0.75, file=i)

    note(46.0, "Falling: " + ", ".join(FALLS))
    for i, name in enumerate(FALLS):
        for take in range(3):
            play(f"fall.{name}", 46.0 + i * 0.7 + take * 0.16, file=take, gain=1.2)
    note(54.6, "A whole bag spills: 20 of them at once")
    for i in range(20):
        play(f"fall.{FALLS[tour.chance.randint(7)]}", 54.6 + 1.1 * tour.chance.random_sample() ** 1.5, tour.chance.randint(3),
             0.3 + 0.6 * tour.chance.random_sample())

    for at, id, long, text in ((56.4, "room.rail", 3.1, "Room: rail in the distance"), (59.2, "room.wind", 3.1, "Wind"),
                               (62.0, "room.stove", 2.9, "Stove"), (64.6, "room.lamp", 1.9, "Lamp")):
        note(at, text)
        hold(id, at, long, 0.4, LIFT)
    note(66.3, "The train arrives, with the station bell and a sigh of steam")
    play("train.arriving", 66.3)
    play("room.bell", 73.0)
    play("train.steam", 74.6)
    note(75.6, "The train leaves")
    play("train.leaving", 75.6)

    note(82.0, "Music: strings, then harmonium, then wood")
    hold("music.strings", 82.0, 13, 1.2, LIFT)
    for start, id in ((85.0, "music.harmonium"), (88.5, "music.wood")):
        layer = tour.load(id, 0)
        cut = layer[synth.samples(start - 82.0):synth.samples(95 - 82.0)]
        tour._add(start, synth.fade(cut, 0.8, 1.2) * LIFT)
    return tour


def kiosk():
    """Only the Kiosk, over the stove: a short clip to listen to on its own."""
    tour = Tour(16.5)
    play, note = tour.play, tour.note
    tour.hold("room.stove", 0, 16.5, 0.8, BED)
    note(0.5, "The shutter comes down")
    play("kiosk.shutter_down", 0.5)
    note(2.1, "The trolley rolls up")
    play("kiosk.trolley", 2.1)
    note(4.1, "Coins, one by one")
    for i in range(5):
        play("kiosk.coin", 4.1 + 0.28 * i, file=i)
    note(6.0, "A stack slides over")
    play("kiosk.coins_slide", 6.0)
    note(7.3, "Seals on felt")
    for i in range(3):
        play("kiosk.seal_felt", 7.3 + 0.55 * i, file=i)
    note(9.3, "The press, twice")
    play("kiosk.press", 9.3)
    play("kiosk.press", 10.6)
    note(12.2, "Buying: coins over, seal down")
    play("kiosk.coins_slide", 12.2)
    play("kiosk.seal_felt", 12.8)
    note(14.0, "The shutter goes up")
    play("kiosk.shutter_up", 14.0)
    return tour


def compare(folder):
    """Each pair: the old sound, a pause, the new one, both at the volume they have in their own mix."""
    old, new = Tour(150, folder), Tour(150)
    now = 0.0
    for id, text in PAIRS:
        for tour, word in ((old, "old"), (new, "new")):
            new.note(now, f"{text}: {word}")
            if id == "music":
                for layer in ("strings", "harmonium", "wood"):
                    tour.hold(f"music.{layer}", now, 7, 0.5, LIFT)
                long = 7
            elif id == "lever.strain":
                tour.hold(id, now, 1.5, 0.1)
                long = 1.5
            elif id == "board.flap_land":
                for i in range(4):
                    tour.play(id, now + 0.35 * i, file=i)
                long = 1.4
            else:
                # Only the braking and the stop of the long train.
                skip = 3.6 if id == "train.arriving" else 0.0
                take = tour.load(id, 0)[synth.samples(skip):]
                tour._add(now, synth.fade(take, start=0.2) if skip else take)
                long = len(take) / synth.RATE
            now += long + (0.5 if word == "old" else 1.1)
    new.out = (old.out + new.out)[: synth.samples(now)]
    return new


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("out")
    choice = parser.add_mutually_exclusive_group()
    choice.add_argument("--before", type=Path)
    choice.add_argument("--kiosk", action="store_true")
    given = parser.parse_args()
    out = given.out
    tour = compare(given.before) if given.before else kiosk() if given.kiosk else record()
    # As loud as the highest peak allows, and nothing is squeezed.
    loud = tour.out * 0.89 / np.max(np.abs(tour.out))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(synth.RATE), "-ac", "1", "-i", "-",
                    "-codec:a", "libmp3lame", "-b:a", "160k", out], input=loud.astype("<f4").tobytes(), check=True)
    for at, text in tour.notes:
        print(f"{int(at // 60)}:{int(at % 60):02}  {text}")


if __name__ == "__main__":
    main()

"""What every sound must keep to. A broken rule stops the build."""

import json
from pathlib import Path

import numpy as np

from . import files, measure
from .registry import SOUNDS

ROOT = Path(__file__).resolve().parents[3]
MOST_BYTES = 12_000_000
MOST_LOST = 12    # Decibels a sound may lose on a small speaker before it needs more middle.


def problems_in(made):
    found = []
    total = 0
    for id, (takes, volume, wavs) in made.items():
        sound = SOUNDS[id]
        total += sum(map(len, wavs))
        if not 1 <= volume <= 100:
            found.append(f"{id}: volume {volume} is outside 1 to 100. Change how loud it should sit in the mix")
        for name, wav in zip(files.names(sound), wavs):
            rate, whole = files.from_wav(wav)
            found += [f"{name}: {text}" for text in _file_problems(sound, rate, whole / 32768)]
        for name, take in zip(files.names(sound), takes):
            if not sound.loop and measure.ending(take) < 22:
                found.append(f"{name}: is cut off while it still sounds")
            sharp = measure.burst(take) + measure.decibels(volume / 100)
            if sharp > measure.MOST_BURST + 0.5:
                found.append(f"{name}: has a spike of {sharp:.0f} in the mix")
            if measure.on_phone(take) > MOST_LOST:
                found.append(f"{name}: loses {measure.on_phone(take):.0f} dB on a phone speaker")
        if sound.order == "rising":
            pitches = [measure.brightness(take) for take in takes]
            if pitches[-1] <= pitches[0]:
                found.append(f"{id}: the steps do not rise")
    if total > MOST_BYTES:
        found.append(f"All files together are {total:,} bytes, and {MOST_BYTES:,} are allowed")
    return found


def _file_problems(sound, rate, take):
    if measure.peak(take) > -1:
        yield "peaks above -1 dB"
    if sound.loop:
        if measure.seam(take) > 1:
            yield "the loop clicks at its joint"
        return
    late = 1000 * np.nonzero(np.abs(take) > 0.001)[0][0] / rate
    if late > 5:
        yield f"starts {late:.1f} ms late"
    if abs(take[0]) > 0.001 or np.max(np.abs(take[-rate // 1000:])) > 0.003:
        yield "clicks at an end"


def missing_materials():
    """Every sound set in the material table needs a falling sound, or a dropped thing is silent."""
    table = json.loads((ROOT / "content" / "materials" / "voxels.json").read_text(encoding="utf-8"))
    needed = {material["sound"] for material in table["materials"]}
    return [f"No falling sound for the sound set '{name}'" for name in sorted(needed) if f"fall.{name}" not in SOUNDS]

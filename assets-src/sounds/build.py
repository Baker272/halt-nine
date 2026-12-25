"""Builds every sound from its recipe.

    python3 assets-src/sounds/build.py            write the sounds into the Unity package
    python3 assets-src/sounds/build.py --check    fail when a stored file does not match its recipe

Needs numpy. Sine and power functions may differ in the last bit of a 64 bit number between
processors, and a value on the edge between two 16 bit steps can then round either way. The check
therefore accepts files of the same length in which no sample is more than one step off. One step
is 90 dB below full scale. The list of sounds has to match exactly.
"""

import argparse
import sys

import numpy as np

# Each group adds its sounds to the registry, in this order.
import groups.board  # noqa: F401
import groups.desk  # noqa: F401
import groups.falling  # noqa: F401
import groups.room  # noqa: F401
import groups.music  # noqa: F401
import groups.kiosk  # noqa: F401
from haltsound import checks, files
from haltsound.registry import SOUNDS

PACKAGE = checks.ROOT / "unity" / "HaltNine" / "Packages" / "com.haltnine.audio"
CLIPS = PACKAGE / "Resources" / "HaltSounds"
LIST = CLIPS / "sounds.json"
STEPS_OFF = 1


def differs(stored, wanted):
    """Why a stored WAV file is not the one the recipe makes, or None."""
    try:
        stored_rate, old = files.from_wav(stored)
    except Exception as error:  # Any unreadable file is simply a wrong file.
        return f"cannot be read ({error})"
    rate, new = files.from_wav(wanted)
    if (stored_rate, len(old)) != (rate, len(new)):
        return "has another length or rate"
    off = int(np.max(np.abs(old.astype(int) - new.astype(int))))
    return f"is {off} steps off" if off > STEPS_OFF else None


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check

    made = files.make_all()
    broken = checks.problems_in(made) + checks.missing_materials()
    for problem in broken:
        print(problem, file=sys.stderr)
    if broken:
        return 1

    wavs = {CLIPS / f"{name}.wav": wav for id, (_, _, all) in made.items() for name, wav in zip(files.names(SOUNDS[id]), all)}
    text = files.to_list({id: volume for id, (_, volume, _) in made.items()})
    size = sum(map(len, wavs.values()))
    if not check:
        for old in set(CLIPS.rglob("*.wav")) - wavs.keys():
            old.unlink()
        for path, wav in wavs.items():
            path.parent.mkdir(parents=True, exist_ok=True)
            # A file that already passes the check stays as it is, so building on another machine
            # does not touch every sound in git.
            if not path.exists() or differs(path.read_bytes(), wav):
                path.write_bytes(wav)
        LIST.write_text(text, encoding="utf-8", newline="\n")
        print(f"{len(made)} sounds in {len(wavs)} files, {size / 1e6:.1f} MB.")
        return 0

    problems = []
    for path, wav in wavs.items():
        why = differs(path.read_bytes(), wav) if path.exists() else "is missing"
        if why:
            problems.append(f"{path.name} {why}")
    if not LIST.exists() or LIST.read_text(encoding="utf-8") != text:
        problems.append("sounds.json is out of date")
    problems += [f"{path.name} has no recipe" for path in sorted(set(CLIPS.rglob("*.wav")) - wavs.keys())]
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(wavs) + 1} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

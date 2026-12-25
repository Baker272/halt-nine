"""Makes every film and packs it for the game.

    python3 assets-src/film/build.py            write the sheets into the package com.haltnine.film
    python3 assets-src/film/build.py --check    fail when a stored sheet does not match its recipe

Needs numpy. The dust is worked out with floating point numbers, whose last bit can differ between processors.
The check therefore compares pixels and accepts files in which no more than one pixel in a thousand is further
off than two steps of 255.
"""

import argparse
import importlib
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

# One thread each, because the films themselves are made side by side.
os.environ.setdefault("OMP_NUM_THREADS", "1")
os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import numpy as np  # noqa: E402

from film import sheet  # noqa: E402
from film.registry import FILMS  # noqa: E402

FOLDER = Path(__file__).resolve().parents[2] / "unity" / "HaltNine" / "Packages" / "com.haltnine.film" / "Resources" / "HaltFilm"
LIST = FOLDER / "films.json"
# Each adds its films to the list, in this order.
for family in ("puffs", "specks", "chips"):
    importlib.import_module(f"film.{family}")
STEPS_OFF, SHARE_OFF = 2, 0.001


def make(id):
    """A film as its line in the list and its sheet."""
    facts = FILMS[id]
    frames = facts.make()
    count, height, width, _ = frames.shape
    # A film that plays once has to end with nothing, or the last frame would blink out.
    if not facts.loop and frames[-1, :, :, 3].max() > 0.02:
        raise ValueError(f"{id} does not fade out")
    line = {
        "id": id, "sheet": f"HaltFilm/{id}", "width": width, "height": height, "frames": count,
        "columns": sheet.layout(count, width, height), "fps": facts.fps, "loop": facts.loop, "smooth": facts.smooth,
        "texel_mm": facts.texel_mm, "anchor": list(facts.anchor), "scroll": list(facts.scroll), "use": facts.use,
    }
    return line, sheet.to_sheet(frames)


def differs(data, wanted):
    """Why a stored sheet is not the one the recipe makes, or None."""
    try:
        stored = sheet.from_png(data)
    except Exception as error:  # Any unreadable file is simply a wrong file.
        return f"cannot be read ({error})"
    if stored.shape != wanted.shape:
        return "has another size"
    off = (np.abs(stored.astype(int) - wanted).max(-1) > STEPS_OFF).mean()
    return f"has {off:.2%} wrong pixels" if off > SHARE_OFF else None


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check
    with ProcessPoolExecutor() as pool:
        made = list(pool.map(make, FILMS))
    text = '{\n  "version": 1,\n  "films": [\n' + ",\n".join(f"    {json.dumps(facts)}" for facts, _ in made) + "\n  ]\n}\n"
    sheets = {FOLDER / f"{facts['id']}.png": pixels for facts, pixels in made}
    problems = []
    for path, pixels in sheets.items():
        why = differs(path.read_bytes(), pixels) if path.exists() else "is missing"
        if why and check:
            problems.append(f"{path.name} {why}")
        elif why:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(sheet.to_png(pixels))
        note = path.with_name(path.name + ".meta")
        # Once Unity has filled in the rest of its notes, they stay as they are.
        if not check and not note.exists():
            note.write_text(sheet.meta(f"Resources/HaltFilm/{path.name}", any(FILMS[path.stem].scroll)), "utf-8", newline="\n")
    strangers = sorted(set(FOLDER.glob("*.png")) - sheets.keys())
    if check:
        if not LIST.exists() or LIST.read_text("utf-8") != text:
            problems.append("films.json is out of date")
        problems += [f"{path.name} has no recipe" for path in strangers]
        for problem in problems:
            print(problem, file=sys.stderr)
        print(f"{len(sheets) + 1} files checked, {len(problems)} problems.")
        return 1 if problems else 0
    for path in strangers:
        path.unlink()
        path.with_name(path.name + ".meta").unlink(missing_ok=True)
    LIST.write_text(text, "utf-8", newline="\n")
    print(f"{len(sheets)} films, {sum(path.stat().st_size for path in sheets) / 1e3:.0f} kB.")
    return 0


if __name__ == "__main__":
    sys.exit(main())

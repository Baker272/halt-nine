"""Writes the light files of the game.

    python3 assets-src/light/build.py                   write the example, and bake the booth if it is out of date
    python3 assets-src/light/build.py --check           fail when a stored file is broken or the layout breaks a rule, say when the bake is old
    python3 assets-src/light/build.py --check --bake    bake again and fail when the stored light is different

The plain check needs numpy. Baking needs bpy==5.3.1 on Python 3.13 and takes about four minutes. Light from an
old bake still fits the game, only a little less well, so a changed model does not fail the plain check.
"""

import argparse
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from multiprocessing import get_context
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from light import booth, example, field, measure  # noqa: E402

PACKAGE = Path(__file__).resolve().parents[2] / "unity" / "HaltNine" / "Packages" / "com.haltnine.film"
EXAMPLE = PACKAGE / "Tests" / "Light" / "example"
LIGHTS = PACKAGE / "Resources" / "HaltLight"
# One file for each time of day. The first one is the light of the whole day.
BOOTH = {"day": LIGHTS / "booth", "dawn": LIGHTS / "dawn", "evening": LIGHTS / "evening"}
# Two bakes on two machines may differ by this much of the light's average. It cannot be seen.
SLACK = 0.02


def text_of(light):
    """The header with one line a field, and one line for each entry of a list of objects."""
    lines = []
    for key, value in field.header(light).items():
        if isinstance(value, list) and value and isinstance(value[0], dict):
            inner = ",\n".join(f"    {json.dumps(entry)}" for entry in value)
            lines.append(f"  {json.dumps(key)}: [\n{inner}\n  ]")
        else:
            lines.append(f"  {json.dumps(key)}: {json.dumps(value)}")
    return "{\n" + ",\n".join(lines) + "\n}\n"


def files(base, light):
    """A light file as (path, bytes)."""
    return {base.with_suffix(".bytes"): field.to_bytes(light), base.with_suffix(".json"): text_of(light).encode()}


def stored(time):
    """The booth's light at a time of day as it is on disk, or None."""
    base = BOOTH[time]
    try:
        return field.from_files(base.with_suffix(".json").read_text("utf-8"), base.with_suffix(".bytes").read_bytes())
    except (OSError, ValueError, KeyError) as error:
        print(f"booth light {base.name} cannot be read: {error}", file=sys.stderr)
        return None


def bake_booth():
    """The light for each time of day. Every bake has a process of its own because Blender holds one scene at a time."""
    jobs = ("lamp", *BOOTH)
    with ProcessPoolExecutor(2, mp_context=get_context("spawn"), max_tasks_per_child=1) as pool:
        found = dict(zip(jobs, pool.map(booth.bake, jobs)))
    return {time: booth.light(time, found["lamp"], found[time]) for time in BOOTH}


def write(made):
    for path, data in made.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    print(f"Wrote {', '.join(path.name for path in made)}.")


def differs(time, old, new):
    """The layers in which a new bake is not the stored light."""
    for name, layer in new.layers.items():
        off = np.abs(old.layers[name] - layer).mean() / layer.mean() if old.layers[name].shape == layer.shape else np.inf
        if off > SLACK:
            yield f"booth light {BOOTH[time].name}, layer {name}: {off:.1%} off"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--bake", action="store_true", help="bake even when nothing changed")
    asked = parser.parse_args()
    made = files(EXAMPLE, example.build())
    old = {time: stored(time) for time in BOOTH}
    stale = [time for time, light in old.items() if light is None or light.about.get("inputs") != booth.inputs(time)]
    if not asked.check:
        write(made)
        if stale or asked.bake:
            for time, light in bake_booth().items():
                write(files(BOOTH[time], light))
        return 0

    problems = [f"{path.name} is out of date" for path, data in made.items() if not path.exists() or path.read_bytes() != data]
    problems += [f"the booth has no light {BOOTH[time].name}" for time, light in old.items() if light is None]
    whole = {time: light for time, light in old.items() if light is not None}
    # The desk lamp is the same lamp all day, so the game may take its layer from any of the files.
    if len({light.layers["lamp"].tobytes() for light in whole.values()}) > 1:
        problems.append("the lamp's layer differs between the times of day")
    if asked.bake:
        for time, light in bake_booth().items():
            if time in whole:
                problems += differs(time, whole[time], light)
    elif stale:
        print(f"Note: models or lamps changed since the light was baked for {', '.join(stale)}. Run build.py to bake again.")
    problems += measure.problems()
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(made) + 2 * len(BOOTH)} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

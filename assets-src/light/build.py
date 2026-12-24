"""Writes the light files of the game.

    python3 assets-src/light/build.py            write them into the package com.haltnine.film
    python3 assets-src/light/build.py --check    fail when a stored file does not match its recipe

Needs numpy.
"""

import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from light import example, field  # noqa: E402

PACKAGE = Path(__file__).resolve().parents[2] / "unity" / "HaltNine" / "Packages" / "com.haltnine.film"
EXAMPLE = PACKAGE / "Tests" / "Light" / "example"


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


def outputs():
    """Every file as (path, bytes)."""
    light = example.build()
    yield EXAMPLE.with_suffix(".bytes"), field.to_bytes(light)
    yield EXAMPLE.with_suffix(".json"), text_of(light).encode()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check
    expected = dict(outputs())
    if not check:
        for path, data in expected.items():
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        print(f"Wrote {len(expected)} files.")
        return 0
    problems = [f"{path.name} is out of date" for path, data in expected.items() if not path.exists() or path.read_bytes() != data]
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(expected)} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

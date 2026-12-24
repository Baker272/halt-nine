"""Builds every model from its recipe.

    python3 assets-src/build.py            write the models into /content/models
    python3 assets-src/build.py --check    fail when a stored model does not match its recipe
"""

import argparse
import importlib
import json
import pkgutil
import sys

import recipes
from haltvox.vox import to_vox
from haltvox.checks import problems_in
from haltvox.volume import ROOT

MODELS = ROOT / "content" / "models"


def build_models():
    """Every recipe run once, as name to (recipe, volume), in name order."""
    built = {}
    for name in sorted(m.name for m in pkgutil.iter_modules(recipes.__path__)):
        recipe = importlib.import_module(f"recipes.{name}")
        built[name] = (recipe, recipe.build())
    return built


def outputs(built):
    """Every generated file as (path, bytes)."""
    for name, (recipe, volume) in built.items():
        yield MODELS / f"{name}.vox", to_vox(volume)
        spaces = [
            {"name": name, "kind": kind, "low": list(low), "high": list(high)}
            for name, kind, low, high in recipe.SPACES
        ]
        facts = {"id": f"model.{name}", "voxel_mm": recipe.VOXEL_MM, "spaces": spaces}
        yield MODELS / f"{name}.json", (json.dumps(facts, indent=2) + "\n").encode()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check

    built = build_models()
    broken = problems_in(built)
    for problem in broken:
        print(problem, file=sys.stderr)
    if broken:
        return 1
    expected = dict(outputs(built))
    if not check:
        MODELS.mkdir(parents=True, exist_ok=True)
        for path, data in expected.items():
            path.write_bytes(data)
        print(f"Wrote {len(expected)} files.")
        return 0

    problems = [f"{p.name} is out of date" for p, data in expected.items() if not p.exists() or p.read_bytes() != data]
    stored = set(MODELS.glob("*"))
    problems += [f"{p.name} has no recipe" for p in sorted(stored - expected.keys())]
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(expected)} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

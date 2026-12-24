"""Builds every model and rig from the recipes.

    python3 assets-src/build.py            write the models and rigs into /content
    python3 assets-src/build.py --check    fail when a stored file does not match its recipe
"""

import argparse
import importlib
import json
import pkgutil
import sys

import people
import recipes
import signs
from haltvox import figure
from haltvox.vox import to_vox
from haltvox.checks import problems_in
from haltvox.volume import ROOT

MODELS = ROOT / "content" / "models"
RIGS = ROOT / "content" / "rigs"
SIGNS = ROOT / "assets-src" / "signs" / "png"


def _modules(package):
    for name in sorted(m.name for m in pkgutil.iter_modules(package.__path__)):
        yield name, importlib.import_module(f"{package.__name__}.{name}")


class _Part:
    """A passenger's part, shaped like a recipe so the checks and writers treat it as one."""

    VOXEL_MM = figure.VOXEL_MM
    SPACES = ()
    KIND = "prop"


def build_all():
    """Every model as name to (recipe, volume), every rig as name to its parts, and what is wrong."""
    built, rigs, hung, worn, problems = {}, {}, {}, [], []
    for name, recipe in _modules(recipes):
        built[name] = (recipe, recipe.build())
        if hasattr(recipe, "WORN"):
            worn.append((name, *recipe.WORN))
        if hasattr(recipe, "PARENT"):
            hung.setdefault(recipe.PARENT, []).append((name, recipe.HANGS))

    # Booth props that carry moving parts.
    for root, children in hung.items():
        parts = [{"name": "base", "model": f"model.{root}"}]
        for child, uses in children:
            for part, joint, pivot, turns in uses:
                parts.append(_part(part, child, "base", joint, pivot, turns))
        rigs[root] = parts

    for person, recipe in _modules(people):
        parts = []
        made = recipe.parts()
        problems += figure.stance_problems(person, made)
        for part, volume, parent, joint, pivot, turns in made:
            model = f"person_{person}_{part}"
            built[model] = (_Part, volume)
            parts.append(_part(part, model, parent, joint, pivot, turns))
        rigs[person] = parts
    # Every hat and face mark, hung on one head. The screen takes the ones the case names.
    face = [{"name": "head", "model": "model.person_porter_head"}]
    face += [_part(part, model, "head", joint, pivot, turns) for model, part, joint, pivot, turns in worn]
    rigs["face"] = face
    return dict(sorted(built.items())), rigs, problems


def _part(name, model, parent, joint, pivot, turns):
    part = {"name": name, "model": f"model.{model}"}
    if parent:
        part.update(parent=parent, joint=list(joint), pivot=list(pivot))
        if turns:
            part["turns"] = {axis: list(turns[axis]) for axis in sorted(turns)}
    return part


def outputs(built, rigs):
    """Every generated file as (path, bytes)."""
    for name, (recipe, volume) in built.items():
        yield MODELS / f"{name}.vox", to_vox(volume)
        spaces = [
            {"name": space, "kind": kind, "low": list(low), "high": list(high)}
            for space, kind, low, high in recipe.SPACES
        ]
        facts = {"id": f"model.{name}", "voxel_mm": recipe.VOXEL_MM, "spaces": spaces}
        yield MODELS / f"{name}.json", (json.dumps(facts, indent=2) + "\n").encode()
    for name in sorted(signs.SIGNS):
        yield SIGNS / f"{name}.png", signs.png(name)
    for name, parts in sorted(rigs.items()):
        # One line a part, so a change reads well in a diff.
        lines = ",\n".join(f"    {json.dumps(part)}" for part in parts)
        yield RIGS / f"{name}.json", f'{{\n  "id": "rig.{name}",\n  "parts": [\n{lines}\n  ]\n}}\n'.encode()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check

    built, rigs, broken = build_all()
    broken += problems_in(built)
    for problem in broken:
        print(problem, file=sys.stderr)
    if broken:
        return 1
    expected = dict(outputs(built, rigs))
    if not check:
        MODELS.mkdir(parents=True, exist_ok=True)
        RIGS.mkdir(parents=True, exist_ok=True)
        SIGNS.mkdir(parents=True, exist_ok=True)
        for path, data in expected.items():
            path.write_bytes(data)
        print(f"Wrote {len(expected)} files.")
        return 0

    problems = [f"{p.name} is out of date" for p, data in expected.items() if not p.exists() or p.read_bytes() != data]
    stored = set(MODELS.glob("*")) | set(RIGS.glob("*")) | set(SIGNS.glob("*"))
    problems += [f"{p.name} has no recipe" for p in sorted(stored - expected.keys())]
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(expected)} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

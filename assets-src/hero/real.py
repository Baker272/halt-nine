"""Gets the real models, so the pictures always show what the recipes on main make."""

import importlib

import people
import recipes


def model(name):
    recipe = importlib.import_module(f"{recipes.__name__}.{name}")
    return recipe.build()


def recipe(name):
    return importlib.import_module(f"{recipes.__name__}.{name}")


def person(name):
    return importlib.import_module(f"{people.__name__}.{name}").parts()


def prop(root, *children):
    """A booth prop with its moving parts, in the shape Stage.rig takes."""
    parts = [("base", model(root), None, None, None, None)]
    for child in children:
        for name, joint, pivot, turns in recipe(child).HANGS:
            parts.append((name, model(child), "base", joint, pivot, turns or {}))
    return parts

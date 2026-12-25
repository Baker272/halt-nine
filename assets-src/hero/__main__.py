"""Renders the hero frames.

    python3 -m pip install bpy==5.3.1 pillow        (Python 3.13)
    python3 assets-src/hero out_folder [--frame booth|plate|town|game] [--size inner|cover] [--draft]

The frame game shows the booth with the game's models, places and cameras in the light of the hero frames. It
also has the sizes half and mac.
A draft is a third of the size with few samples, for checking a change.
"""

import argparse
import importlib
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

FRAMES = ("booth", "plate", "town")
# Rendered only when asked for by name.
OTHERS = ("game",)
SIZES = {"inner": (2504, 2256), "cover": (1080, 2520)}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--frame", choices=FRAMES + OTHERS)
    parser.add_argument("--size", choices=("inner", "cover", "half", "mac"))
    parser.add_argument("--time", choices=("dawn", "day", "evening"), help="for the frame game")
    parser.add_argument("--draft", action="store_true")
    asked = parser.parse_args()
    if asked.time and asked.frame != "game":
        parser.error("only the frame game has times")

    from hero.stage import Stage

    asked.folder.mkdir(parents=True, exist_ok=True)
    for frame in [asked.frame] if asked.frame else FRAMES:
        scene = importlib.import_module(f"hero.{frame}")
        sizes = getattr(scene, "SIZES", SIZES)
        if asked.size and asked.size not in sizes:
            parser.error(f"{frame} has no size {asked.size}")
        for size in [asked.size] if asked.size else sizes:
            stage = Stage()
            scene.build(stage, size, **({"time": asked.time} if asked.time else {}))
            width, height = sizes[size]
            pixels = (width // 3, height // 3) if asked.draft else (width, height)
            target = asked.folder / f"{'_'.join(filter(None, (frame, asked.time, size)))}.png"
            stage.render(target, pixels, 24 if asked.draft else scene.SAMPLES, **scene.GRADE)
            print(target, flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())

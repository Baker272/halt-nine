"""Renders the hero frames.

    python3 -m pip install bpy==5.3.1 pillow        (Python 3.13)
    python3 assets-src/hero out_folder [--frame booth|plate|town] [--size inner|cover] [--draft]

A draft is a third of the size with few samples, for checking a change.
"""

import argparse
import importlib
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

FRAMES = ("booth", "plate", "town")
SIZES = {"inner": (2504, 2256), "cover": (1080, 2520)}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--frame", choices=FRAMES)
    parser.add_argument("--size", choices=SIZES)
    parser.add_argument("--draft", action="store_true")
    asked = parser.parse_args()

    from hero.stage import Stage

    asked.folder.mkdir(parents=True, exist_ok=True)
    for frame in [asked.frame] if asked.frame else FRAMES:
        scene = importlib.import_module(f"hero.{frame}")
        for size in [asked.size] if asked.size else SIZES:
            stage = Stage()
            scene.build(stage, size)
            width, height = SIZES[size]
            pixels = (width // 3, height // 3) if asked.draft else (width, height)
            target = asked.folder / f"{frame}_{size}.png"
            stage.render(target, pixels, 24 if asked.draft else scene.SAMPLES, **scene.GRADE)
            print(target, flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())

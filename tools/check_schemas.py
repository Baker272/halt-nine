"""Checks every content file against its JSON schema.

The loader in Halt.Content is the real judge. This keeps the schemas that editors use honest.
Needs: pip install jsonschema==4.25.1
"""

import json
import sys
from pathlib import Path

from jsonschema import Draft202012Validator

CONTENT = Path(__file__).resolve().parent.parent / "content"

SCHEMA_BY_PATTERN = {
    "materials/voxels.json": "voxel-materials",
    "models/*.json": "model",
    "rigs/*.json": "rig",
    "rules/board.json": "board-rules",
    "rules/desk.json": "desk-rules",
    "seals/*.json": "seal",
    "strings/en/*.json": "strings",
    "world/goods.json": "goods",
    "world/people.json": "people",
    "world/places.json": "places",
    "world/purposes.json": "purposes",
    "world/regions.json": "regions",
    "world/themes.json": "themes",
}


def main() -> int:
    problems = []
    unchecked = {p for p in CONTENT.rglob("*.json") if p.parent.name != "schemas"}
    checked = 0
    for pattern, name in SCHEMA_BY_PATTERN.items():
        schema = json.loads((CONTENT / "schemas" / f"{name}.schema.json").read_text("utf-8"))
        Draft202012Validator.check_schema(schema)
        validator = Draft202012Validator(schema)
        for path in sorted(CONTENT.glob(pattern)):
            unchecked.discard(path)
            checked += 1
            for error in validator.iter_errors(json.loads(path.read_text("utf-8"))):
                problems.append(f"{path.relative_to(CONTENT)}: {error.json_path}: {error.message}")

    problems += [f"{p.relative_to(CONTENT)}: no schema covers this file" for p in sorted(unchecked)]
    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{checked} files checked, {len(problems)} problems.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

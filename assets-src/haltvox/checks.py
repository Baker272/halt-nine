"""The art rules a machine can check, so a broken model never reaches the content folder."""

from itertools import permutations

from .volume import load_materials

# The bag every forbidden item must be able to hide in.
FIRST_BAG = "suitcase_oxblood"


def _sides(low, high):
    return [high[axis] - low[axis] for axis in range(3)]


def _fits(size, room):
    """True when some quarter turn of the box goes into the room."""
    return any(all(a <= b for a, b in zip(turned, room)) for turned in permutations(size))


def problems_in(built):
    """What breaks the rules, as text. built maps a name to (recipe, volume)."""
    classes = {entry["id"]: entry["contraband"] for entry in load_materials().values()}
    bag = built[FIRST_BAG][0]
    rooms = [_sides(low, high) for _, kind, low, high in bag.SPACES if kind == "hiding"]
    problems = []
    for name, (recipe, volume) in built.items():
        filled = list(volume.solid())
        if recipe.SPACES:
            for space, _, low, high in recipe.SPACES:
                inside = sum(all(low[a] <= voxel[a] < high[a] for a in range(3)) for voxel in filled)
                if inside:
                    problems.append(f"{name}: the space {space} holds {inside} voxels and must be empty")
            continue

        for axis in range(3):
            used = [voxel[axis] for voxel in filled]
            if min(used) != 0 or max(used) != volume.size[axis] - 1:
                problems.append(f"{name}: has an empty border")
                break
        forbidden = [voxel[3] for voxel in filled if classes[voxel[3]] != "none"]
        if not forbidden:
            continue
        if len(set(forbidden)) != 1 or len(forbidden) * 2 <= len(filled):
            problems.append(f"{name}: must be mostly one contraband material of its own")
        if not any(_fits(volume.size, room) for room in rooms):
            problems.append(f"{name}: {volume.size} fits no hiding place in {FIRST_BAG}")
    return problems

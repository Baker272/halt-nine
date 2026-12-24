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


def _leaks(volume, spaces):
    """True when air from outside can walk into the open room of a bag."""
    filled = {voxel[:3] for voxel in volume.solid()}
    seen = {(-1, -1, -1)}
    waiting = [(-1, -1, -1)]
    while waiting:
        x, y, z = waiting.pop()
        for near in ((x + 1, y, z), (x - 1, y, z), (x, y + 1, z), (x, y - 1, z), (x, y, z + 1), (x, y, z - 1)):
            if near in seen or near in filled or not all(-1 <= near[a] <= volume.size[a] for a in range(3)):
                continue
            seen.add(near)
            waiting.append(near)
    return any(
        all(low[a] <= cell[a] < high[a] for a in range(3))
        for _, kind, low, high in spaces
        if kind == "items"
        for cell in seen
    )


def problems_in(built):
    """What breaks the rules, as text. built maps a name to (recipe, volume)."""
    classes = {entry["id"]: entry["contraband"] for entry in load_materials().values()}
    bag = built[FIRST_BAG][0]
    rooms = [_sides(low, high) for _, kind, low, high in bag.SPACES if kind == "hiding"]
    open_rooms = [
        _sides(low, high) for recipe, _ in built.values() for _, kind, low, high in recipe.SPACES if kind == "items"
    ]
    problems = []
    for name, (recipe, volume) in built.items():
        filled = list(volume.solid())
        if recipe.SPACES:
            if _leaks(volume, recipe.SPACES):
                problems.append(f"{name}: the shell has a gap into the room for belongings")
            for space, _, low, high in recipe.SPACES:
                inside = sum(all(low[a] <= voxel[a] < high[a] for a in range(3)) for voxel in filled)
                if inside:
                    problems.append(f"{name}: the space {space} holds {inside} voxels and must be empty")
            for i, (one, _, low, high) in enumerate(recipe.SPACES):
                if any(high[a] > volume.size[a] for a in range(3)):
                    problems.append(f"{name}: the space {one} sticks out of the model")
                for two, _, other_low, other_high in recipe.SPACES[i + 1 :]:
                    if all(low[a] < other_high[a] and other_low[a] < high[a] for a in range(3)):
                        problems.append(f"{name}: the spaces {one} and {two} overlap")
            continue

        if getattr(recipe, "KIND", "item") == "prop":
            if any(classes[voxel[3]] != "none" for voxel in filled):
                problems.append(f"{name}: booth props must not use a contraband material")
            continue

        for axis in range(3):
            used = [voxel[axis] for voxel in filled]
            if min(used) != 0 or max(used) != volume.size[axis] - 1:
                problems.append(f"{name}: has an empty border")
                break
        if not any(_fits(volume.size, room) for room in open_rooms):
            problems.append(f"{name}: {volume.size} fits in no bag")
        forbidden = [voxel[3] for voxel in filled if classes[voxel[3]] != "none"]
        if not forbidden:
            continue
        if len(set(forbidden)) != 1 or len(forbidden) * 2 <= len(filled):
            problems.append(f"{name}: must be mostly one contraband material of its own")
        if not any(_fits(volume.size, room) for room in rooms):
            problems.append(f"{name}: {volume.size} fits no hiding place in {FIRST_BAG}")
    return problems

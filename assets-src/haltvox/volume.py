"""A box of material ids that recipes draw into. X is right, Y is up, Z is away."""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
AIR = 0


def load_materials():
    """The material table by key."""
    table = json.loads((ROOT / "content" / "materials" / "voxels.json").read_text("utf-8"))
    return {entry["key"]: entry for entry in table["materials"]}


class Volume:
    def __init__(self, size_x, size_y, size_z):
        self.size = (size_x, size_y, size_z)
        self._voxels = bytearray(size_x * size_y * size_z)
        self._ids = {key: entry["id"] for key, entry in load_materials().items()}

    def _index(self, x, y, z):
        size_x, size_y, size_z = self.size
        if not (0 <= x < size_x and 0 <= y < size_y and 0 <= z < size_z):
            raise IndexError(f"({x}, {y}, {z}) is outside {self.size}")
        return x + size_x * (y + size_y * z)

    def get(self, x, y, z):
        return self._voxels[self._index(x, y, z)]

    def set(self, x, y, z, material):
        self._voxels[self._index(x, y, z)] = self._ids[material] if material else AIR

    def box(self, low, high, material):
        """Fills from low up to but not including high. A material of None carves air."""
        for z in range(low[2], high[2]):
            for y in range(low[1], high[1]):
                for x in range(low[0], high[0]):
                    self.set(x, y, z, material)

    def solid(self):
        """Every filled voxel as (x, y, z, id), in a fixed order."""
        size_x, size_y, size_z = self.size
        for z in range(size_z):
            for y in range(size_y):
                for x in range(size_x):
                    voxel = self._voxels[x + size_x * (y + size_y * z)]
                    if voxel:
                        yield x, y, z, voxel

    def trimmed(self):
        """A copy cut tight to the filled voxels, which is how every item is stored."""
        filled = list(self.solid())
        low = [min(voxel[axis] for voxel in filled) for axis in range(3)]
        high = [max(voxel[axis] for voxel in filled) for axis in range(3)]
        result = Volume(*(high[axis] - low[axis] + 1 for axis in range(3)))
        for x, y, z, material in filled:
            result._voxels[result._index(x - low[0], y - low[1], z - low[2])] = material
        return result

    def set_id(self, x, y, z, material_id):
        """Sets a voxel by its stored number, for copying from another volume."""
        self._voxels[self._index(x, y, z)] = material_id

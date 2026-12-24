"""Writes .vox files that open in common voxel editors. The colour number is the material id."""

import struct

from .volume import load_materials


def _part(tag, body):
    return tag + struct.pack("<ii", len(body), 0) + body


def to_vox(volume):
    size_x, size_y, size_z = volume.size
    voxels = list(volume.solid())

    # Z is up in .vox files, so Y and Z swap places.
    size = struct.pack("<iii", size_x, size_z, size_y)
    body = struct.pack("<i", len(voxels)) + b"".join(
        struct.pack("<BBBB", x, z, y, voxel) for x, y, z, voxel in voxels
    )

    # The first palette entry in the file is colour number 1.
    palette = bytearray(256 * 4)
    for entry in load_materials().values():
        at = (entry["id"] - 1) * 4
        palette[at : at + 4] = bytes.fromhex(entry["middle"][1:]) + b"\xff"

    parts = _part(b"SIZE", size) + _part(b"XYZI", body) + _part(b"RGBA", bytes(palette))
    return b"VOX " + struct.pack("<i", 150) + b"MAIN" + struct.pack("<ii", 0, len(parts)) + parts

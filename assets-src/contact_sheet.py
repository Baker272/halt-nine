"""Renders every model into one picture for review.

    python3 -m pip install bpy==5.3.1        (Python 3.13)
    python3 assets-src/contact_sheet.py sheet.png [model ...]

Uses the material table for colour, roughness, metal and glow, so it previews what the game shows.
"""

import importlib
import math
import pkgutil
import sys
import tempfile
from pathlib import Path

import bpy
import numpy
from mathutils import Vector

import recipes
from haltvox.volume import load_materials


TILE = (900, 700)
SAMPLES = 24
FACES = (
    ((1, 0, 0), ((1, 0, 0), (1, 1, 0), (1, 1, 1), (1, 0, 1))),
    ((-1, 0, 0), ((0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0))),
    ((0, 1, 0), ((0, 1, 0), (0, 1, 1), (1, 1, 1), (1, 1, 0))),
    ((0, -1, 0), ((0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1))),
    ((0, 0, 1), ((0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1))),
    ((0, 0, -1), ((0, 0, 0), (0, 1, 0), (1, 1, 0), (1, 0, 0))),
)


def linear(hex_colour):
    """Blender wants linear light, content stores screen colours."""
    channels = (int(hex_colour[i : i + 2], 16) / 255 for i in (1, 3, 5))
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels) + (1.0,)


def make_materials():
    result = {}
    for entry in load_materials().values():
        material = bpy.data.materials.new(entry["key"])
        material.use_nodes = True
        shader = material.node_tree.nodes["Principled BSDF"]
        shader.inputs["Base Color"].default_value = linear(entry["middle"])
        shader.inputs["Roughness"].default_value = 1 - entry["smoothness"] / 255
        shader.inputs["Metallic"].default_value = entry["metallic"] / 255
        shader.inputs["Emission Color"].default_value = linear(entry["light"])
        shader.inputs["Emission Strength"].default_value = entry["glow"] / 255 * 6
        result[entry["id"]] = material
    return result


def make_object(name, volume, voxel_mm, materials):
    scale = voxel_mm / 1000
    filled = {(x, y, z): v for x, y, z, v in volume.solid()}
    points, faces, used = [], [], []
    slots = {v: i for i, v in enumerate(sorted(set(filled.values())))}
    for (x, y, z), voxel in filled.items():
        for (dx, dy, dz), corners in FACES:
            if (x + dx, y + dy, z + dz) in filled:
                continue
            start = len(points)
            # Blender has Z up and Y away.
            points.extend(((x + a) * scale, (z + c) * scale, (y + b) * scale) for a, b, c in corners)
            faces.append((start, start + 1, start + 2, start + 3))
            used.append(slots[voxel])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    for voxel in slots:
        mesh.materials.append(materials[voxel])
    mesh.polygons.foreach_set("material_index", used)
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(thing)
    size = [s * scale for s in volume.size]
    thing.location = (-size[0] / 2, -size[2] / 2, 0)
    return thing, size


def add_light(name, kind, energy, colour, location, target, size):
    light = bpy.data.lights.new(name, kind)
    light.energy = energy
    light.color = linear(colour)[:3]
    light.size = size
    thing = bpy.data.objects.new(name, light)
    thing.location = location
    thing.rotation_euler = (Vector(target) - Vector(location)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(thing)


def set_stage(size):
    reach = max(size)
    middle = (0, 0, size[1] * 0.45)
    ground = bpy.data.materials.new("ground")
    ground.use_nodes = True
    ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = linear("#1B2430")
    ground.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
    bpy.ops.mesh.primitive_plane_add(size=reach * 40)
    bpy.context.object.data.materials.append(ground)

    add_light("key", "AREA", 95 * reach * reach, "#F2B84B", (-1.5 * reach, -1.6 * reach, 1.9 * reach), middle, reach * 0.5)
    add_light("fill", "AREA", 34 * reach * reach, "#8FA9B5", (2.0 * reach, -1.0 * reach, 1.0 * reach), middle, reach * 1.5)
    add_light("rim", "AREA", 70 * reach * reach, "#DDF3F0", (0.8 * reach, 2.0 * reach, 1.4 * reach), middle, reach * 0.6)

    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.data.lens = 70
    angle = math.radians(24)
    distance = 3.1 * reach
    camera.location = (math.sin(angle) * distance, -math.cos(angle) * distance, size[1] * 0.45 + 0.75 * reach)
    camera.rotation_euler = (Vector(middle) - camera.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(camera)
    bpy.context.scene.camera = camera


def render(recipe, name, target):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = linear("#3C5468")
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = 1.6
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = TILE
    scene.view_settings.view_transform = "AgX"
    _, size = make_object(name, recipe.build(), recipe.VOXEL_MM, make_materials())
    set_stage(size)
    scene.render.filepath = str(target)
    bpy.ops.render.render(write_still=True)


def main():
    if len(sys.argv) < 2:
        print(__doc__, file=sys.stderr)
        return 2

    wanted = sys.argv[2:] or [m.name for m in pkgutil.iter_modules(recipes.__path__)]
    columns = math.ceil(math.sqrt(len(wanted)))
    rows = math.ceil(len(wanted) / columns)
    sheet = numpy.zeros((rows * TILE[1], columns * TILE[0], 4), dtype=numpy.float32)
    with tempfile.TemporaryDirectory() as folder:
        for i, name in enumerate(wanted):
            tile = Path(folder) / f"{name}.png"
            render(importlib.import_module(f"recipes.{name}"), name, tile)
            image = bpy.data.images.load(str(tile))
            pixels = numpy.empty(TILE[0] * TILE[1] * 4, dtype=numpy.float32)
            image.pixels.foreach_get(pixels)
            # Rows count from the bottom in Blender images.
            top = (rows - 1 - i // columns) * TILE[1]
            left = (i % columns) * TILE[0]
            sheet[top : top + TILE[1], left : left + TILE[0]] = pixels.reshape(TILE[1], TILE[0], 4)
    result = bpy.data.images.new("sheet", columns * TILE[0], rows * TILE[1])
    result.pixels.foreach_set(sheet.ravel())
    result.filepath_raw = str(Path(sys.argv[1]).resolve())
    result.file_format = "PNG"
    result.save()
    return 0


if __name__ == "__main__":
    sys.exit(main())

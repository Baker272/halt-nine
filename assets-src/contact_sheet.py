"""Renders every model into one picture for review: one row each, with its X-ray beside it.

    python3 -m pip install bpy==5.3.1 pillow        (Python 3.13)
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
from mathutils import Vector
from PIL import Image, ImageDraw, ImageFont

import recipes
from haltvox.volume import load_materials


TILE = (540, 420)
CAPTION = 44
# X-ray: one scale for every item, so sizes compare. Bigger models shrink to fit.
PIXELS_PER_VOXEL = 9
# Summed density that reaches the hottest colour, and the colour stops on the way there.
XRAY_FULL = 1800
XRAY_RAMP = ((0, "#0E1A22"), (60, "#DDF3F0"), (300, "#8FCFCA"), (750, "#1F7A7C"), (XRAY_FULL, "#F2B84B"))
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
    bpy.ops.mesh.primitive_plane_add(size=reach * 400)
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
    scene.view_settings.exposure = 0.7
    _, size = make_object(name, recipe.build(), recipe.VOXEL_MM, make_materials())
    set_stage(size)
    scene.render.filepath = str(target)
    bpy.ops.render.render(write_still=True)


def xray_colour(total):
    for (low, from_colour), (high, to_colour) in zip(XRAY_RAMP, XRAY_RAMP[1:]):
        if total <= high:
            break
    share = min(1.0, (total - low) / (high - low))
    pairs = ((int(from_colour[i : i + 2], 16), int(to_colour[i : i + 2], 16)) for i in (1, 3, 5))
    return tuple(round(a + (b - a) * share) for a, b in pairs)


def xray(volume):
    """Density added up along Z, the same sum the game's plate makes."""
    density = {entry["id"]: entry["density"] for entry in load_materials().values()}
    totals = {}
    for x, y, _, voxel in volume.solid():
        totals[x, y] = totals.get((x, y), 0) + density[voxel]
    width, height = volume.size[0], volume.size[1]
    plate = Image.new("RGB", (width, height), xray_colour(0))
    for (x, y), total in totals.items():
        plate.putpixel((x, height - 1 - y), xray_colour(total))
    scale = min(PIXELS_PER_VOXEL, (TILE[0] - 20) / width, (TILE[1] - 20) / height)
    plate = plate.resize((round(width * scale), round(height * scale)), Image.Resampling.NEAREST)
    tile = Image.new("RGB", TILE, xray_colour(0))
    tile.paste(plate, ((TILE[0] - plate.width) // 2, (TILE[1] - plate.height) // 2))
    return tile


def caption(name, volume, voxel_mm):
    classes = {entry["id"]: entry["contraband"] for entry in load_materials().values()}
    found = sorted({classes[voxel] for *_, voxel in volume.solid()} - {"none"})
    size = " x ".join(f"{side * voxel_mm / 10:g}" for side in volume.size)
    kind = f"   FORBIDDEN, class {found[0].upper()}" if found else ""
    return f"{name.replace('_', ' ')}   {size} cm{kind}", "#F2B84B" if found else "#E9EDE6"


def main():
    if len(sys.argv) < 2:
        print(__doc__, file=sys.stderr)
        return 2

    wanted = sys.argv[2:] or [m.name for m in pkgutil.iter_modules(recipes.__path__)]
    row = TILE[1] + CAPTION
    sheet = Image.new("RGB", (TILE[0] * 2, row * len(wanted)), "#1B2430")
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default(30)
    with tempfile.TemporaryDirectory() as folder:
        for i, name in enumerate(wanted):
            recipe = importlib.import_module(f"recipes.{name}")
            volume = recipe.build()
            tile = Path(folder) / f"{name}.png"
            render(recipe, name, tile)
            text, colour = caption(name, volume, recipe.VOXEL_MM)
            draw.text((16, i * row + 6), text, font=font, fill=colour)
            sheet.paste(Image.open(tile).convert("RGB"), (0, i * row + CAPTION))
            sheet.paste(xray(volume), (TILE[0], i * row + CAPTION))
    sheet.save(sys.argv[1])
    return 0


if __name__ == "__main__":
    sys.exit(main())

"""Puts voxel volumes, lights and a camera into Blender and renders the picture.

Scenes use Blender's axes in metres: X right, Y away from the viewer, Z up. Volumes keep their own
axes (Z away), and place() does the swap.
"""

import math

import bpy
import numpy as np
from mathutils import Matrix, Vector

from .palette import all_materials

# Each side of a voxel: its normal, then the two directions along the face, as X, Y, Z of the volume.
_SIDES = (
    ((1, 0, 0), (0, 1, 0), (0, 0, 1)),
    ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),
    ((0, 1, 0), (0, 0, 1), (1, 0, 0)),
    ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
    ((0, 0, 1), (1, 0, 0), (0, 1, 0)),
    ((0, 0, -1), (0, 1, 0), (1, 0, 0)),
)
_CORNERS = ((-1, -1), (1, -1), (1, 1), (-1, 1))
# How far an exposed edge moves from the middle colour to the light one.
EDGE_WEAR = 0.55


def linear(hex_colour):
    """Blender wants linear light, content stores screen colours."""
    channels = (int(hex_colour[i : i + 2], 16) / 255 for i in (1, 3, 5))
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels) + (1.0,)


def as_array(volume):
    """The volume's ids as an array indexed [x, y, z]."""
    size_x, size_y, size_z = volume.size
    return np.frombuffer(bytes(volume._voxels), np.uint8).reshape(size_z, size_y, size_x).transpose(2, 1, 0)


class Stage:
    def __init__(self):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.scene = bpy.context.scene
        self.scene.world = bpy.data.worlds.new("world")
        self.scene.world.use_nodes = True
        self._table = {entry["id"]: entry for entry in all_materials().values()}
        self._materials = {}
        self.fog = None
        self.unfogged = []

    # Materials

    def material(self, number):
        """Dark in corners, middle in the open, as the game's mesher does, with light on worn edges."""
        if number in self._materials:
            return self._materials[number]
        entry = self._table[number]
        material = bpy.data.materials.new(entry["key"])
        material.use_nodes = True
        nodes, links = material.node_tree.nodes, material.node_tree.links
        shader = nodes["Principled BSDF"]
        shade = nodes.new("ShaderNodeAttribute")
        shade.attribute_name = "shade"
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].color = linear(entry["dark"])
        ramp.color_ramp.elements[1].color = linear(entry["light"])
        middle = ramp.color_ramp.elements.new(0.5)
        middle.color = linear(entry["middle"])
        links.new(shade.outputs["Fac"], ramp.inputs["Fac"])
        links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
        shader.inputs["Roughness"].default_value = max(0.12, 1 - entry["smoothness"] / 255)
        shader.inputs["Metallic"].default_value = entry["metallic"] / 255
        if entry["glow"]:
            shader.inputs["Emission Color"].default_value = linear(entry["light"])
            shader.inputs["Emission Strength"].default_value = entry["glow"] / 255 * 5
        self._materials[number] = material
        return material

    # Things

    def mesh(self, volume, voxel_mm, name="voxels"):
        """A mesh with one quad per open voxel side and corner shading in the "shade" attribute."""
        ids = volume if isinstance(volume, np.ndarray) else as_array(volume)
        padded = np.pad(ids, 1)
        solid = padded > 0
        points, shades, used = [], [], []
        for normal, along_u, along_v in _SIDES:
            front = np.roll(solid, tuple(-n for n in normal), (0, 1, 2))
            x, y, z = np.nonzero(solid & ~front)
            if not len(x):
                continue
            cell = np.stack((x, y, z), 1)
            normal, along_u, along_v = map(np.array, (normal, along_u, along_v))

            def at(offset):
                spot = cell + offset
                return solid[spot[:, 0], spot[:, 1], spot[:, 2]]

            for u, v in _CORNERS:
                side_u, side_v = at(normal + u * along_u), at(normal + v * along_v)
                diagonal = at(normal + u * along_u + v * along_v)
                open_sides = 3 - side_u.astype(int) - side_v - diagonal
                open_sides[side_u & side_v] = 0
                edge = ~at(u * along_u) & ~side_u | ~at(v * along_v) & ~side_v
                shade = 0.5 * open_sides / 3
                shade[edge & (open_sides == 3)] = 0.5 + 0.5 * EDGE_WEAR
                shades.append(shade)
                points.append(cell - 1 + (1 + normal + u * along_u + v * along_v) / 2)
            used.append(ids[x - 1, y - 1, z - 1])
        # Each side added its four corners one after the other. Put them back together per face.
        faces = [np.stack(points[i : i + 4], 1) for i in range(0, len(points), 4)]
        shade = np.concatenate([np.stack(shades[i : i + 4], 1).ravel() for i in range(0, len(shades), 4)])
        corners = np.concatenate(faces).reshape(-1, 3)[:, (0, 2, 1)] * voxel_mm / 1000
        used = np.concatenate(used)

        mesh = bpy.data.meshes.new(name)
        count = len(corners) // 4
        mesh.vertices.add(len(corners))
        mesh.vertices.foreach_set("co", corners.astype(np.float32).ravel())
        mesh.loops.add(len(corners))
        # Swapping Y and Z mirrors the volume, so the winding turns round here.
        order = np.arange(len(corners)).reshape(-1, 4)[:, ::-1].ravel()
        mesh.loops.foreach_set("vertex_index", order)
        mesh.polygons.add(count)
        mesh.polygons.foreach_set("loop_start", np.arange(0, len(corners), 4))
        slots = np.unique(used)
        for number in slots:
            mesh.materials.append(self.material(int(number)))
        mesh.polygons.foreach_set("material_index", np.searchsorted(slots, used))
        mesh.attributes.new("shade", "FLOAT", "POINT").data.foreach_set("value", shade.astype(np.float32))
        mesh.update()
        return mesh

    def add(self, data, matrix, name="thing"):
        thing = bpy.data.objects.new(name, data)
        thing.matrix_world = matrix
        self.scene.collection.objects.link(thing)
        return thing

    def place(self, volume, voxel_mm, at, turn=0, tip=0, roll=0, pivot=(0.5, 0, 0.5), scale=1):
        """Stands a volume so that its pivot (a share of its size, in volume axes) is at a point.

        turn is around the upright axis, tip around X, roll around Y, all in degrees.
        """
        size = (volume.shape if isinstance(volume, np.ndarray) else volume.size)
        middle = Vector((size[0] * pivot[0], size[2] * pivot[2], size[1] * pivot[1])) * voxel_mm / 1000
        matrix = (
            Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, "Z")
            @ Matrix.Rotation(math.radians(tip), 4, "X") @ Matrix.Rotation(math.radians(roll), 4, "Y")
            @ Matrix.Scale(scale, 4) @ Matrix.Translation(-middle)
        )
        return self.add(self.mesh(volume, voxel_mm), matrix)

    def copies(self, volume, voxel_mm, spots):
        """Stands the same volume at many spots: (at, turn in degrees, scale)."""
        first, things = None, []
        for at, turn, scale in spots:
            if first is None:
                first = self.place(volume, voxel_mm, at, turn=turn, scale=scale)
                size = volume.size
                middle = Vector((size[0] / 2, size[2] / 2, 0)) * voxel_mm / 1000
                things.append(first)
                continue
            matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Scale(scale, 4)
            things.append(self.add(first.data, matrix @ Matrix.Translation(-middle), "copy"))
        return things

    def rig(self, parts, voxel_mm, at, turn=0, pose=None, swap=None, only=None):
        """Stands a jointed model. parts are (name, volume, parent, joint, pivot, limits), parents first.

        pose gives degrees per part as {"x": .., "y": .., "z": ..} with the signs of docs/CORE.md, and must
        stay inside the part's limits. swap replaces every material, for things made of one.
        """
        pose, corner, lowest, things = pose or {}, {}, 0, []

        def spot(voxel):
            return Matrix.Translation(Vector((voxel[0], voxel[2], voxel[1])) * voxel_mm / 1000)

        for name, volume, parent, joint, pivot, limits in parts:
            if parent is None:
                corner[name] = Matrix.Translation((-volume.size[0] * voxel_mm / 2000, -volume.size[2] * voxel_mm / 2000, 0))
            else:
                angles = pose.get(name, {})
                for axis, degrees in angles.items():
                    low, high = limits[axis]
                    if not low <= degrees <= high:
                        raise ValueError(f"{name} cannot turn {degrees} degrees around {axis}")
                turned = (
                    Matrix.Rotation(math.radians(-angles.get("y", 0)), 4, "Z")
                    @ Matrix.Rotation(math.radians(-angles.get("x", 0)), 4, "X")
                    @ Matrix.Rotation(math.radians(-angles.get("z", 0)), 4, "Y")
                )
                corner[name] = corner[parent] @ spot(joint) @ turned @ spot(pivot).inverted()
            lowest = min(lowest, corner[name].translation.z)
        ground = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Translation((0, 0, -lowest))
        for name, volume, *_ in parts:
            if only and name not in only:
                continue
            thing = self.add(self.mesh(volume, voxel_mm, name), ground @ corner[name], name)
            if swap:
                for slot in range(len(thing.data.materials)):
                    thing.data.materials[slot] = swap
            things.append(thing)
        return things

    # Light and camera

    def sky(self, colour, strength):
        background = self.scene.world.node_tree.nodes["Background"]
        background.inputs[0].default_value = linear(colour)
        background.inputs[1].default_value = strength

    def light(self, kind, watts, colour, at, towards=None, size=0.1, size_y=None, spread=None, cone=None):
        data = bpy.data.lights.new(kind.lower(), kind)
        data.energy = watts
        data.color = linear(colour)[:3]
        if kind == "AREA":
            data.size = size
            if size_y:
                data.shape, data.size_y = "RECTANGLE", size_y
            if spread:
                data.spread = math.radians(spread)
        else:
            data.shadow_soft_size = size
        if cone:
            data.spot_size, data.spot_blend = math.radians(cone), 0.6
        aim = Matrix.Identity(4)
        if towards is not None:
            aim = (Vector(towards) - Vector(at)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
        return self.add(data, Matrix.Translation(at) @ aim, kind.lower())

    def camera(self, at, towards, lens, focus=None, aperture=None, shift=(0, 0)):
        """lens is for a 36 mm sensor along the longer side of the picture."""
        data = bpy.data.cameras.new("camera")
        data.lens = lens
        data.shift_x, data.shift_y = shift
        data.clip_end = 500
        if aperture:
            data.dof.use_dof = True
            data.dof.focus_distance = (Vector(focus) - Vector(at)).length
            data.dof.aperture_fstop = aperture
        aim = (Vector(towards) - Vector(at)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
        self.scene.camera = self.add(data, Matrix.Translation(at) @ aim, "camera")

    # Flat cards for fog and glowing plates

    def card(self, name, pixels, matrix, width, height, glow=1.0, smooth=True, solid=False):
        """A flat picture that gives off its own light. pixels is height x width x 4, linear, top row first."""
        image = bpy.data.images.new(name, pixels.shape[1], pixels.shape[0], alpha=True, float_buffer=True)
        image.colorspace_settings.name = "Linear Rec.709"
        image.alpha_mode = "CHANNEL_PACKED"
        image.pixels.foreach_set(pixels[::-1].astype(np.float32).ravel())
        image.pack()
        mesh = bpy.data.meshes.new(name)
        across, up = width / 2, height / 2
        mesh.from_pydata([(-across, 0, -up), (across, 0, -up), (across, 0, up), (-across, 0, up)], [], [(0, 1, 2, 3)])
        mesh.uv_layers.new(name="uv").data.foreach_set("uv", (0, 0, 1, 0, 1, 1, 0, 1))
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        nodes, links = material.node_tree.nodes, material.node_tree.links
        nodes.clear()
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = image
        texture.interpolation = "Linear" if smooth else "Closest"
        texture.extension = "EXTEND"
        light = nodes.new("ShaderNodeEmission")
        light.inputs["Strength"].default_value = glow
        links.new(texture.outputs["Color"], light.inputs["Color"])
        output = nodes.new("ShaderNodeOutputMaterial")
        if solid:
            links.new(light.outputs[0], output.inputs["Surface"])
        else:
            clear, mix = nodes.new("ShaderNodeBsdfTransparent"), nodes.new("ShaderNodeMixShader")
            links.new(texture.outputs["Alpha"], mix.inputs[0])
            links.new(clear.outputs[0], mix.inputs[1])
            links.new(light.outputs[0], mix.inputs[2])
            links.new(mix.outputs[0], output.inputs["Surface"])
        mesh.materials.append(material)
        thing = self.add(mesh, matrix, name)
        if not solid:
            thing.visible_shadow = thing.visible_diffuse = thing.visible_glossy = False
        return thing

    # The picture

    def render(self, target, size, samples, **grade):
        """Renders in linear light, adds bloom around whatever is brighter than the screen, then grades."""
        scene = self.scene
        scene.render.engine = "CYCLES"
        cycles = scene.cycles
        cycles.samples = samples
        cycles.use_adaptive_sampling = True
        cycles.adaptive_threshold = 0.02
        cycles.use_denoising = True
        cycles.max_bounces = 6
        cycles.diffuse_bounces = 3
        cycles.glossy_bounces = 3
        cycles.transparent_max_bounces = 64
        cycles.sample_clamp_indirect = 4
        cycles.caustics_reflective = cycles.caustics_refractive = False
        cycles.seed = 9
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.image_settings.file_format = "OPEN_EXR"
        scene.render.image_settings.color_depth = "16"
        raw = f"{target}.exr"
        scene.render.filepath = raw
        bpy.ops.render.render(write_still=True)
        if self.fog:
            np.save(f"{target}.npy", self._add_fog(raw, size))
        finish(raw, target, fogged=f"{target}.npy" if self.fog else None, **grade)

    def _add_fog(self, raw, size):
        """Renders the height of everything in view, then lays the fog over the picture."""
        scene, layer = self.scene, bpy.context.view_layer
        height = bpy.data.materials.new("height")
        height.use_nodes = True
        nodes, links = height.node_tree.nodes, height.node_tree.links
        nodes.clear()
        where, split = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ")
        lift, light = nodes.new("ShaderNodeMath"), nodes.new("ShaderNodeEmission")
        lift.inputs[1].default_value = 10
        links.new(where.outputs["Position"], split.inputs[0])
        links.new(split.outputs["Z"], lift.inputs[0])
        links.new(lift.outputs[0], light.inputs["Color"])
        links.new(light.outputs[0], nodes.new("ShaderNodeOutputMaterial").inputs["Surface"])
        layer.material_override = height
        for thing in self.unfogged:
            thing.hide_render = True
        scene.cycles.samples, scene.cycles.use_denoising, scene.cycles.use_adaptive_sampling = 1, False, False
        scene.cycles.pixel_filter_type = "BOX"
        scene.cycles.filter_width = 0.01
        scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0
        scene.render.resolution_x, scene.render.resolution_y = 2 * size[0], 2 * size[1]
        scene.render.image_settings.color_depth = "32"
        scene.render.filepath = f"{raw}.height.exr"
        bpy.ops.render.render(write_still=True)
        scene.render.resolution_x, scene.render.resolution_y = size
        heights = read_light(scene.render.filepath)[:, :, 0] - 10
        # Nothing there means the ground went out of view, so the fog runs on.
        heights[heights < -5] = 0
        camera = scene.camera
        frame = [camera.matrix_world.to_3x3() @ corner for corner in camera.data.view_frame(scene=scene)]
        top_right, low_right, low_left, top_left = (np.array(corner) for corner in frame)
        return self.fog.over(read_light(raw)[:, :, :3], heights, np.array(camera.matrix_world.translation), (low_left, low_right, top_left))


def read_light(path):
    """An EXR as height x width x 4 in linear light, bottom row first."""
    image = bpy.data.images.load(str(path), check_existing=False)
    width, height = image.size
    light = np.empty(width * height * 4, np.float32)
    image.pixels.foreach_get(light)
    bpy.data.images.remove(image)
    return light.reshape(height, width, 4)


def _blur(picture, radius):
    """Three box blurs in a row, close enough to a round one."""
    for axis in (0, 1):
        for _ in range(3):
            padded = np.pad(picture, [(radius + 1, radius) if a == axis else (0, 0) for a in range(3)], mode="edge")
            total = np.cumsum(padded, axis, dtype=np.float64)
            wide = 2 * radius + 1
            picture = (np.take(total, range(wide, total.shape[axis]), axis) - np.take(total, range(0, total.shape[axis] - wide), axis)) / wide
    return picture.astype(np.float32)


def _miniature(light, blur):
    """Softens the far and near ends of a view from above, the way a close-up lens would.

    blur is (from, to) as shares of the height, where the picture is sharp, and the widest radius as a share.
    """
    low, high, widest = blur
    rows = np.linspace(0, 1, len(light))
    amount = np.clip(np.maximum((low - rows) / max(low, 1e-6), (rows - high) / (1 - high)), 0, 1)
    radius = max(1, round(widest * len(light)))
    soft = _blur(light, max(1, radius // 3))
    softer = _blur(light, radius)
    first, second = np.clip(amount * 2, 0, 1)[:, None, None], np.clip(amount * 2 - 1, 0, 1)[:, None, None]
    return ((light * (1 - first) + soft * first) * (1 - second) + softer * second).astype(np.float32)


def finish(raw, target, exposure=0.0, bloom=0.06, look="AgX - Medium High Contrast", miniature=None, fogged=None):
    """Bloom and grade. Works from the saved light, so the look can change without a new render."""
    light = read_light(raw)
    height, width = light.shape[:2]
    if fogged:
        light[:, :, :3] = np.load(fogged)
    if miniature:
        light[:, :, :3] = _miniature(light[:, :, :3], miniature)
    # The glow is wide, so a quarter of the size is plenty.
    high, wide = height // 4 * 4, width // 4 * 4
    small = light[:high, :wide, :3].reshape(high // 4, 4, wide // 4, 4, 3).mean((1, 3))
    bright = np.minimum(np.maximum(small - 1.0 / 2**exposure, 0), 12)
    glow = sum(_blur(bright, max(1, round(min(width, height) / 4 * share))) for share in (0.006, 0.02, 0.06)) / 3
    big = np.repeat(np.repeat(glow, 4, 0), 4, 1)
    big = _blur(np.pad(big, ((0, height - high), (0, width - wide), (0, 0)), mode="edge"), 2)
    light[:, :, :3] += big * bloom * 10
    image = bpy.data.images.new("finished", width, height, alpha=False, float_buffer=True)
    image.colorspace_settings.name = "Linear Rec.709"
    image.pixels.foreach_set(light.ravel())
    image.update()
    scene = bpy.context.scene
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = look
    scene.view_settings.exposure = exposure
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_depth = "8"
    scene.render.image_settings.color_mode = "RGB"
    image.save_render(str(target), scene=scene)
    bpy.data.images.remove(image)

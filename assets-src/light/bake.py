"""Asks Blender's path tracer how much light arrives at chosen spots of the booth.

Every number is what URP calls light on a white surface: colour on screen = surface colour x number x the
light's colour and strength. All lamps are white here, so the game can pick colour and strength later.
"""

import math

import bpy
import numpy as np
from mathutils import Matrix, Vector

from hero.stage import Stage

from .field import SIDES

# A Blender lamp of this many watts is as bright as a URP lamp of strength 1.
WATTS_PER_STRENGTH = 4 * math.pi**2


def to_blender(spot):
    """Game axes to Blender axes and back: up and away swap."""
    return Vector((spot[0], spot[2], spot[1]))


class Room:
    """The booth in Blender, lit by one layer of light."""

    def __init__(self, things, layer, lamp):
        self.stage = Stage()
        meshes = {}
        for thing in things:
            key = (thing.ids.tobytes(), thing.ids.shape, thing.voxel_mm)
            if key not in meshes:
                meshes[key] = self.stage.mesh(thing.ids, thing.voxel_mm, thing.name)
            self.stage.add(meshes[key], Matrix.Translation(to_blender(thing.corner)), thing.name)
        # Things that glow are for the eye. In the bake only the lamps give light.
        for material in bpy.data.materials:
            material.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 0
        getattr(self, f"_light_{layer}")(lamp)
        scene = self.stage.scene
        scene.render.engine = "CYCLES"
        scene.cycles.seed = 9
        scene.cycles.max_bounces = 8
        scene.cycles.diffuse_bounces = 6
        scene.cycles.caustics_reflective = scene.cycles.caustics_refractive = False
        scene.cycles.sample_clamp_indirect = 0

    def _light_lamp(self, lamp):
        self.stage.sky("#000000", 0)
        key = self.stage.light("POINT", WATTS_PER_STRENGTH, "#FFFFFF", to_blender(lamp["place"]), size=0.03)
        self._narrow(key.data, to_blender(lamp["aim"]) - to_blender(lamp["place"]), lamp["cone"], lamp["core"])
        self.stage.light("POINT", WATTS_PER_STRENGTH * lamp["bulb_share"], "#FFFFFF", to_blender(lamp["bulb"]), size=0.02)

    @staticmethod
    def _narrow(light, way, cone, core):
        """Turns a lamp that shines everywhere into a cone that fades to its edge just as URP's spot light does."""
        light.use_nodes = True
        nodes, links = light.node_tree.nodes, light.node_tree.links
        edge, full = (math.cos(math.radians(angle / 2)) for angle in (cone, core))
        ray, along = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeVectorMath")
        along.operation = "DOT_PRODUCT"
        along.inputs[1].default_value = way.normalized()
        links.new(ray.outputs["Incoming"], along.inputs[0])
        inside, square = nodes.new("ShaderNodeMapRange"), nodes.new("ShaderNodeMath")
        inside.inputs["From Min"].default_value, inside.inputs["From Max"].default_value = edge, full
        links.new(along.outputs["Value"], inside.inputs["Value"])
        square.operation = "POWER"
        square.inputs[1].default_value = 2
        links.new(inside.outputs["Result"], square.inputs[0])
        links.new(square.outputs[0], nodes["Emission"].inputs["Strength"])

    def _light_still(self, _):
        # Dusk through the window, the weak light of the room behind the player, and a little from all around,
        # in the shares of the approved picture.
        self.stage.sky("#FFFFFF", 0.05)
        self.stage.light("AREA", 40, "#FFFFFF", (-0.5, 0.83, 0.81), (-0.04, 0.03, 0.06), 1.0, 0.8)
        self.stage.light("AREA", 26, "#FFFFFF", (-1.7, -2.2, 1.6), (0, 0, 0), 1.8)

    def arriving(self, spots, sides, across, samples, indirect_only):
        """The light on a small card at every spot, as an array of spots x 3.

        sides are indices into SIDES. A card is `across` metres wide, throws no shadow and is never seen.
        """
        spots, sides = np.asarray(spots, np.float64), np.asarray(sides)
        count = len(spots)
        width = math.ceil(math.sqrt(count))
        height = math.ceil(count / width)
        normal = np.array(SIDES, np.float64)[sides][:, (0, 2, 1)]
        along = np.roll(np.abs(normal), 1, axis=1)
        other = np.cross(normal, along)
        middle = spots[:, (0, 2, 1)]
        corners = np.stack([middle + (u * along + v * other) * across / 2 for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))], 1)
        mesh = bpy.data.meshes.new("cards")
        mesh.vertices.add(count * 4)
        mesh.vertices.foreach_set("co", corners.astype(np.float32).ravel())
        mesh.loops.add(count * 4)
        mesh.loops.foreach_set("vertex_index", np.arange(count * 4))
        mesh.polygons.add(count)
        mesh.polygons.foreach_set("loop_start", np.arange(0, count * 4, 4))
        column, row = np.arange(count) % width, np.arange(count) // width
        uv = np.stack([np.stack([(column + u) / width, (row + v) / height], 1) for u, v in ((0, 0), (1, 0), (1, 1), (0, 1))], 1)
        mesh.uv_layers.new(name="uv").data.foreach_set("uv", uv.astype(np.float32).ravel())
        mesh.update()

        image = bpy.data.images.new("arriving", width, height, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        white = bpy.data.materials.new("card")
        white.use_nodes = True
        nodes = white.node_tree.nodes
        nodes.clear()
        surface = nodes.new("ShaderNodeBsdfDiffuse")
        surface.inputs["Color"].default_value = (1, 1, 1, 1)
        white.node_tree.links.new(surface.outputs[0], nodes.new("ShaderNodeOutputMaterial").inputs["Surface"])
        target = nodes.new("ShaderNodeTexImage")
        target.image = image
        nodes.active = target
        mesh.materials.append(white)
        cards = self.stage.add(mesh, Matrix.Identity(4), "cards")
        for ray in ("camera", "diffuse", "glossy", "transmission", "volume_scatter", "shadow"):
            setattr(cards, f"visible_{ray}", False)
        bpy.context.view_layer.objects.active = cards
        cards.select_set(True)
        self.stage.scene.cycles.samples = samples
        self.stage.scene.cycles.use_denoising = False
        self.stage.scene.cycles.use_adaptive_sampling = False
        bpy.ops.object.bake(type="DIFFUSE", pass_filter={"INDIRECT"} if indirect_only else {"DIRECT", "INDIRECT"}, margin=0, use_clear=True)
        found = np.empty(width * height * 4, np.float32)
        image.pixels.foreach_get(found)
        bpy.data.objects.remove(cards)
        bpy.data.images.remove(image)
        return found.reshape(-1, 4)[:count, :3]

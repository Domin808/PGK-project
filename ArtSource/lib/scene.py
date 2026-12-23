"""Preview renders: the character card, the game camera and simple materials."""
import math

import bpy
import numpy as np
from mathutils import Matrix, Vector

from . import palette

GAME_FOV, GAME_PITCH, GAME_YAW = 35, 50, 45      # degrees, the same as the camera in the game


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("World")
    scene.unit_settings.system = "METRIC"
    scene.render.fps = 30
    scene.view_settings.view_transform = "Standard"


def flat_material(name, color, smoothness=0.1):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    shader = material.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*palette.linear(color), 1)
    shader.inputs["Roughness"].default_value = 1 - smoothness
    return material


def textured_material(name, color, normal=None, mask=None):
    """Material that shows exported textures the way URP Lit will: back faces are invisible."""
    material = bpy.data.materials.new(name)
    material.use_backface_culling = True
    material.use_nodes = True
    tree = material.node_tree
    shader = tree.nodes["Principled BSDF"]

    def image(path, data):
        node = tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(path), check_existing=True)
        if data:
            node.image.colorspace_settings.name = "Non-Color"
            node.image.alpha_mode = "CHANNEL_PACKED"
        return node

    tree.links.new(image(color, False).outputs["Color"], shader.inputs["Base Color"])
    if normal:
        bump = tree.nodes.new("ShaderNodeNormalMap")
        tree.links.new(image(normal, True).outputs["Color"], bump.inputs["Color"])
        tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    if mask:
        source = image(mask, True)
        split = tree.nodes.new("ShaderNodeSeparateColor")
        invert = tree.nodes.new("ShaderNodeMath")
        invert.operation, invert.inputs[0].default_value = "SUBTRACT", 1
        tree.links.new(source.outputs["Color"], split.inputs["Color"])
        tree.links.new(split.outputs["Red"], shader.inputs["Metallic"])
        tree.links.new(source.outputs["Alpha"], invert.inputs[1])
        tree.links.new(invert.outputs[0], shader.inputs["Roughness"])
    return material


def look(obj, position, target):
    position = Vector(position)
    direction = Vector(target) - position
    obj.matrix_world = Matrix.LocRotScale(position, direction.to_track_quat("-Z", "Y"), None)


def sun(direction, energy, color, angle=6):
    light = bpy.data.lights.new("Sun", "SUN")
    light.energy, light.color, light.angle = energy, color, math.radians(angle)
    obj = bpy.data.objects.new("Sun", light)
    bpy.context.scene.collection.objects.link(obj)
    look(obj, Vector(direction) * -10, (0, 0, 0))
    return obj


def ambient(color, strength):
    world = bpy.context.scene.world
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    if background is None:
        background = world.node_tree.nodes.new("ShaderNodeBackground")
        output = world.node_tree.nodes.new("ShaderNodeOutputWorld")
        world.node_tree.links.new(background.outputs[0], output.inputs[0])
    background.inputs[0].default_value = (*color, 1)
    background.inputs[1].default_value = strength


def camera(vertical_fov):
    data = bpy.data.cameras.new("Camera")
    data.sensor_fit = "VERTICAL"
    data.angle = math.radians(vertical_fov)
    data.clip_end = 500
    obj = bpy.data.objects.new("Camera", data)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.scene.camera = obj
    return obj


def card_camera(angle, center=0.9, height=1.9, pitch=6):
    """Long lens that shows `height` metres. Angle 0 is the front, 90 the character's left side."""
    fov = 9
    distance = height / 2 / math.tan(math.radians(fov / 2))
    a, p = math.radians(angle), math.radians(pitch)
    direction = Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)))
    target = Vector((0, 0, center))
    obj = camera(fov)
    look(obj, target + direction * distance, target)
    return obj


def game_camera(target=(0, 0, 0), distance=26):
    """The player's view. The game camera looks along +X +Z in Unity, which is -X -Y in Blender."""
    pitch, yaw = math.radians(GAME_PITCH), math.radians(GAME_YAW)
    direction = Vector((math.sin(yaw) * math.cos(pitch), math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
    obj = camera(GAME_FOV)
    look(obj, Vector(target) + direction * distance, target)
    return obj


def render(path, width, height, samples=32):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = samples
    scene.eevee.use_shadows = True
    scene.render.resolution_x, scene.render.resolution_y = width, height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def read_image(path):
    """Pixels as (height, width, 3), first row at the top."""
    image = bpy.data.images.load(str(path))
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)[::-1, :, :3]

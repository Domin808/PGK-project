"""Preview renders of the settler: four sides like on the character card, a test pose and the game camera."""
import os

import bpy

from lib import check, geometry as geo, rigging, scene

VIEWS = {"front": 0, "three_quarter": 30, "side": 90, "back": 180}

# right arm raised as for a swing, left arm out, a step forward and a turned head
RAISED_ARM = {
    "Spine": [("turn", -10)], "Chest": [("turn", -12), ("pitch", 4)], "Head": [("turn", 16), ("roll", 4)],
    "UpperArm_R": [("roll", 64), ("turn", 24)], "LowerArm_R": [("roll", 42)], "Fingers_R": [("roll", -70)],
    "UpperArm_L": [("pitch", 34)], "LowerArm_L": [("pitch", 40)],
    "UpperLeg_L": [("pitch", 28)], "LowerLeg_L": [("pitch", -24)], "UpperLeg_R": [("pitch", -22)],
    "LowerLeg_R": [("pitch", -14)], "Foot_R": [("pitch", 14)],
}


def card_light():
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    scene.ambient((0.80, 0.82, 0.90), 0.50)
    scene.sun((0.45, 0.85, -0.80), 2.9, (1.0, 0.94, 0.84), 25)
    scene.sun((-0.9, 0.4, -0.2), 0.7, (1.0, 0.88, 0.76), 40)
    scene.sun((-0.3, -0.9, -0.5), 1.6, (0.80, 0.88, 1.0), 25)


def backdrop(color=(0.012, 0.022, 0.045)):
    """Dark blue behind the model without changing how the model is lit."""
    world = bpy.context.scene.world
    nodes, links = world.node_tree.nodes, world.node_tree.links
    if "Backdrop" in nodes:
        return
    light = nodes["Background"]
    back = nodes.new("ShaderNodeBackground")
    back.name = "Backdrop"
    back.inputs[0].default_value = (*color, 1)
    rays, choose = nodes.new("ShaderNodeLightPath"), nodes.new("ShaderNodeMixShader")
    output = next(n for n in nodes if n.type == "OUTPUT_WORLD")
    links.new(rays.outputs["Is Camera Ray"], choose.inputs[0])
    links.new(light.outputs[0], choose.inputs[1])
    links.new(back.outputs[0], choose.inputs[2])
    links.new(choose.outputs[0], output.inputs[0])


def plate():
    angles = geo.ring(48)
    parts = []
    for name, radius, low, high, color in (("plate", 0.47, -0.10, -0.035, "stone_dark"), ("snow", 0.44, -0.035, 0.0, "snow")):
        grid = [[(0, 0, low)] * 48] + [[(c * r, s * r, z) for c, s in zip(*angles)]
                                      for r, z in ((radius * 0.98, low), (radius, high - 0.01), (radius * 0.97, high))]
        parts.append(geo.Part(name, grid + [[(0, 0, high)] * 48], color=color))
    return [geo.build(p.name, [p], scene.flat_material("Preview_" + p.name, p.color)) for p in parts]


def render_all(rig, body, worn, folder):
    path = lambda name: os.path.join(folder, name + ".png")
    for name, pose in (("rest", {}), ("raised arm", RAISED_ARM)):
        rigging.set_pose(rig, pose)
        print("%s: visible back faces %.3f%% without the pack, %.3f%% with it, longest edge stretch %.2fx" % (
            name, check.back_faces([body]) * 100, check.back_faces([body, worn]) * 100, check.stretch(body)))
    rigging.set_pose(rig, {})
    card_light()
    backdrop()
    stand = plate()
    for name, angle in VIEWS.items():
        scene.card_camera(angle, center=0.86, height=2.06)
        worn.hide_render = False
        scene.render(path(name), 900, 1100)
        worn.hide_render = True
        scene.render(path(name + "_no_pack"), 900, 1100)
    worn.hide_render = False
    rigging.set_pose(rig, RAISED_ARM)
    for name, angle in (("pose_front", 0), ("pose_back", 215), ("pose_side", -70)):
        scene.card_camera(angle, center=0.86, height=2.06)
        scene.render(path(name), 900, 1100)
    rigging.set_pose(rig, {})
    for obj in stand:
        bpy.data.objects.remove(obj)
    game_view(rig, body, worn, path)


def game_view(rig, body, worn, path):
    """The player's view from 26 m: four settlers on grass, snow and sand, turned in different directions."""
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    scene.ambient((0.55, 0.66, 0.85), 0.75)
    scene.sun((-0.75, 0.15, -0.8), 3.0, (1.0, 0.92, 0.80), 3)
    for index, color in enumerate(("sand", "grass", "grass_dry", "snow", "snow_shade")):
        x = (index - 2) * 3.2
        corners = [[(x - 1.6, -40, 0), (x + 1.6, -40, 0)], [(x - 1.6, 40, 0), (x + 1.6, 40, 0)]]
        ground = geo.Part("ground_" + color, corners, closed=False, color=color)
        ground.outside = (0, 0, 1)
        obj = geo.build(ground.name, [ground], scene.flat_material("Preview_" + color, color, 0.0))
        obj.rotation_euler[2] = -0.785398
    copies = []
    side = 0.70710678
    for index, (turn, pack) in enumerate(((135, False), (100, True), (180, True), (150, False), (-40, True))):
        offset = (index - 2) * 3.2
        for source in (body, worn) if pack else (body,):
            copy = source.copy()
            copy.modifiers.clear()
            copy.parent = None
            copy.location = (offset * side, -offset * side, 0)
            copy.rotation_euler[2] = turn * 0.0174533
            bpy.context.scene.collection.objects.link(copy)
            copies.append(copy)
    body.hide_render = worn.hide_render = True
    scene.game_camera((0, 0, 0.9), 26)
    scene.render(path("game_camera"), 1920, 1080)
    scene.game_camera((0, 0, 0.9), 14)
    scene.render(path("game_camera_close"), 1920, 1080)
    body.hide_render = worn.hide_render = False

"""Strips of frames for every clip: a side view, the game camera from close up and from its usual distance."""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix, Vector

import hero_animations as clips
from lib import check, geometry as geo, scene

COLUMNS = 10
# rows of a strip: (view, direction the settler faces in degrees)
VIEWS = (("card", 35), ("card", -70), ("close", 20), ("close", 200), ("game", 20))
SIZES = {"card": (300, 340), "close": (300, 300), "game": (300, 200)}


def boxes(parts):
    """Stand-in tool: every part is (centre, size, colour). The shaft runs along +Z and the blade faces +Y."""
    made = []
    for center, size, color in parts:
        x, y, z = (s / 2 for s in size)
        rows = [[(sx * x, sy * y, h) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for h in (-z, z)]
        grid = np.array([[(0, 0, -z)] * 4] + rows + [[(0, 0, z)] * 4]) + center
        made.append(geo.Part("tool_" + color, grid, color=color))
    return [geo.build("Preview_" + p.name, [p], scene.flat_material("Preview_" + p.name, p.color)) for p in made]


def tool(kind):
    if kind is None:
        return []
    shaft = {"axe": (-0.36, 0.62), "pick": (-0.36, 0.60), "rod": (-0.32, 1.10), "hammer": (-0.12, 0.36)}[kind]
    parts = [((0, 0, sum(shaft) / 2), (0.045, 0.045, shaft[1] - shaft[0]), "wood_light")]
    parts += {"axe": [((0, 0.06, 0.55), (0.05, 0.24, 0.16), "metal")],
              "pick": [((0, 0, 0.55), (0.06, 0.56, 0.07), "metal")],
              "rod": [((0, 0.05, 0.10), (0.05, 0.09, 0.09), "metal")],
              "hammer": [((0, 0, 0.33), (0.10, 0.20, 0.10), "metal")]}[kind]
    return boxes(parts)


def hold(rig, parts):
    bone = rig.pose.bones["Hand_R"].matrix
    for part in parts:
        part.matrix_world = rig.matrix_world @ bone @ Matrix.Translation(clips.GRIP_R)


def camera(view, facing):
    for obj in [o for o in bpy.data.objects if o.type == "CAMERA"]:
        bpy.data.objects.remove(obj)
    if view == "card":
        return scene.card_camera(facing, center=0.92, height=2.5, pitch=12)
    distance = 14 if view == "close" else 26
    obj = scene.game_camera((0, 0, 0.8), distance)
    # only the part of a 1080 pixel high screen around the settler
    obj.data.angle = 2 * math.atan(math.tan(math.radians(scene.GAME_FOV / 2)) * SIZES[view][1] / 1080)
    return obj


def lights():
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    scene.ambient((0.55, 0.66, 0.85), 0.75)
    scene.sun((-0.75, 0.15, -0.8), 3.0, (1.0, 0.92, 0.80), 3)


def ground():
    part = geo.Part("ground", [[(-30, -30, 0), (30, -30, 0)], [(-30, 30, 0), (30, 30, 0)]], closed=False, color="grass")
    part.outside = (0, 0, 1)
    return geo.build("Preview_ground", [part], scene.flat_material("Preview_ground", "grass", 0.0))


def strip(rig, name, action, folder, views=VIEWS, columns=COLUMNS):
    """One picture: a row for each view, a column for each moment. The hit is always one of the columns."""
    count = round(clips.CLIPS[name][0] * clips.FPS)
    moments = [round(i * count / columns) for i in range(columns)]
    rig.animation_data.action = action
    parts = tool(clips.CLIPS[name][3])
    rows, file = [], os.path.join(folder, "_frame.png")
    for view, facing in views:
        width, height = SIZES[view]
        camera(view, facing if view == "card" else 0)
        rig.rotation_euler[2] = 0 if view == "card" else math.radians(135 + facing)
        row = []
        for frame in moments:
            bpy.context.scene.frame_set(frame)
            bpy.context.view_layer.update()
            hold(rig, parts)
            scene.render(file, width, height, 8)
            picture = scene.read_image(file).copy()
            picture[:, :2] = 0.2
            row.append(picture)
        rows.append(np.concatenate(row, axis=1))
    rig.rotation_euler[2] = 0
    for part in parts:
        bpy.data.objects.remove(part)
    os.remove(file)
    save(os.path.join(folder, name + ".png"), np.concatenate(rows, axis=0))


def save(path, pixels):
    height, width = pixels.shape[:2]
    image = bpy.data.images.new("strip", width, height)
    image.pixels.foreach_set(np.dstack([pixels, np.ones((height, width))])[::-1].astype(np.float32).ravel())
    image.filepath_raw, image.file_format = path, "PNG"
    image.save()
    bpy.data.images.remove(image)


def measure(rig, body, name, action, poses):
    """Prints what can go wrong: sinking into the ground, sliding boots, a jump in the loop, a torn mesh."""
    rig.animation_data.action = action
    soles = [v.index for v in body.data.vertices if v.co.z < 0.004]
    count = len(poses)
    lowest, stretch, tracks = 1.0, 0.0, []
    for frame in range(0, count, max(count // 30, 1)):
        bpy.context.scene.frame_set(frame)
        points = check.posed(body)[0]
        lowest = min(lowest, min(points[i].z for i in soles))
        stretch = max(stretch, check.stretch(body))
    slide = 0.0
    if name == "Walk":                          # the toe of a boot on the ground must keep pace with the ground
        toe = lambda i, side: poses[i % count].placed["Foot_" + side] @ (poses[0].bones["Foot_" + side][0] + clips.TOE)
        for i in range(count):
            for side, phase in (("L", 0), ("R", 0.5)):
                if (i / count + phase) % 1 < clips.STEP_SHARE - 1 / count:
                    moved = toe(i + 1, side) - toe(i, side) - Vector((0, clips.WALK_SPEED / clips.FPS, 0))
                    slide = max(slide, moved.length * 100)
    speeds = []
    for i in range(count):
        a, b = poses[i], poses[(i + 1) % count]
        speeds.append(max((a.placed[n] @ a.bones[n][1] - b.placed[n] @ b.bones[n][1]).length for n in a.bones))
    text = "check %-6s lowest sole %.1f cm, longest edge stretch %.2fx, last frame to first %.1f cm (largest step %.1f cm)"
    print(text % (name, lowest * 100, stretch, speeds[-1] * 100, max(speeds) * 100)
          + (", boots on the ground slide %.2f cm per frame" % slide if name == "Walk" else ""))
    if name in ("Chop", "Mine", "Build"):
        i = round(count * clips.HIT) % count
        point, shaft, _ = clips.tool_in_hand(poses[i])
        tip = point + shaft * 0.55
        print("      at the hit: grip %s, 55 cm up the shaft %s" % (tuple(round(v, 2) for v in point), tuple(round(v, 2) for v in tip)))


def render_all(rig, body, worn, made, folder, only=None):
    lights()
    ground()
    worn.hide_render = True
    for name, (action, poses) in made.items():
        if only and name not in only:
            continue
        measure(rig, body, name, action, poses)
        strip(rig, name, action, folder)
    worn.hide_render = False
    clips.rest(rig)

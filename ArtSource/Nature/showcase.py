"""Shared command line for sets of static models: builds, checks, exports and renders them.

A model script lists its models and calls run():

    MODELS = {"TreeStump": (tree_stump, 800)}       # name: (function returning pieces, triangle budget)
    showcase.run(__doc__, MODELS)

A function may also return {"SupplyChest": pieces, "Lid": (pieces, pivot)}: the first entry is the model
and the others become its separate child objects, each turning around its own pivot.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix

from lib import check, export, geometry as geo, scene, textures
from . import kit


def build(name, make, material):
    pieces = make()
    if not isinstance(pieces, dict):
        return [kit.model(name, pieces, material)]
    objects = []
    for child, value in pieces.items():
        inner, pivot = value if isinstance(value, tuple) else (value, (0, 0, 0))
        objects.append(kit.model(child, inner, material, pivot, objects[0] if objects else None))
    return objects


def run(description, models):
    options = export.arguments(description, only=("", "comma separated names; every model when empty"),
                               hero=("", "folder with Hero.fbx, shown next to the models in the previews"),
                               palette=("", "also write the shared palette texture to this PNG file"))
    chosen = [n for n in options.only.split(",") if n] or list(models)
    scene.reset()
    folder = options.previews or bpy.app.tempdir
    picture = os.path.join(folder, "Palette.png")
    textures.save_palette(picture)
    if options.palette:      # needed after adding a colour to lib/palette.py
        textures.save_palette(os.path.abspath(options.palette))
    material = scene.textured_material(kit.MATERIAL, picture)
    built = {}
    failed = []
    for name in chosen:
        make, budget = models[name]
        objects = build(name, make, material)
        built[name] = objects
        (width, depth, height, top), triangles = kit.size(objects)
        reach = max(width, depth) * 0.75
        floor = ground("grass", reach)      # hides what is buried, as the terrain does in the game
        holes = check.back_faces(objects + [floor], views=48, grid=48, lowest=0.05) * 100
        bpy.data.objects.remove(floor)
        bpy.context.view_layer.update()
        print("%-22s %5d / %d triangles   %.2f x %.2f x %.2f m, top at %.2f   holes %.2f%%" % (
            name, triangles, budget, width, depth, height, top, holes))
        if triangles > budget:
            failed.append(name)
        kit.export_static(os.path.join(options.out, name + ".fbx"), objects)
    if options.previews:
        render_all(built, options.previews, options.hero)
        os.remove(picture)
    if failed:
        raise SystemExit("Over the triangle budget: " + ", ".join(failed))


# --- previews ------------------------------------------------------------------------------------------

def light():
    """The sun and sky of the game, see docs/STYLE.md."""
    scene.ambient((0.55, 0.66, 0.85), 0.75)
    scene.sun((-0.75, 0.15, -0.8), 3.0, (1.0, 0.92, 0.80), 3)


def ground(color, reach=60):
    edge = [[(-reach, -reach, 0), (reach, -reach, 0)], [(-reach, reach, 0), (reach, reach, 0)]]
    part = geo.Part("ground", edge, closed=False, color=color)
    part.outside = (0, 0, 1)
    return geo.build("Ground", [part], scene.flat_material("Ground_" + color, color, 0.0))


def person(folder):
    """The settler for scale, or a plain capsule 1.8 m tall."""
    folder = os.path.abspath(folder) if folder else ""
    path = os.path.join(folder, "Hero.fbx")
    if os.path.isfile(path):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path, use_anim=False)
        made = [o for o in bpy.data.objects if o not in before]
        look = scene.textured_material("Hero_Preview", *(os.path.join(folder, "Hero_%s.png" % k) for k in ("BaseColor", "Normal", "Mask")))
        for obj in made:
            if obj.type == "MESH":
                obj.data.materials.clear()
                obj.data.materials.append(look)
        return [o for o in made if o.parent is None], made
    capsule = kit.model("Capsule", [kit.puff((0, 0, 0.35), 0.35, "coat", 9, 14), kit.puff((0, 0, 1.45), 0.35, "coat", 9, 14),
                                    kit.lathe([(0.35, 0.35), (0.35, 1.45)], "coat", 14)], scene.flat_material("Capsule", "coat"))
    return [capsule], [capsule]


def place(objects, x, y, turn=0.0):
    """Moves a model whose first object is the parent of the rest."""
    objects[0].matrix_world = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")


def render_all(built, folder, hero):
    """One close picture per model, seen from the direction of the game camera, with the settler for scale."""
    light()
    roots, everyone = person(hero)
    for name, objects in built.items():
        for other in built.values():
            for obj in other:
                obj.hide_render = other is not objects
        floor = ground(biome(name))
        (width, depth, height, top), _ = kit.size(objects)
        side = max(width, depth) / 2 + 0.55
        for root in roots:      # to the left of the model on the screen, facing the camera
            root.location = (0.7071 * side, -0.7071 * side, 0)
            root.rotation_euler[2] += math.radians(135) - root.rotation_euler[2]
        view = max(height, 1.8) * 1.05 + max(width, depth) * 0.75
        camera = scene.card_camera(135, center=height * 0.42, height=max(view, (2 * side + 1.4) * 0.80), pitch=38)
        scene.render(os.path.join(folder, name + ".png"), 900, 800)
        bpy.data.objects.remove(camera)
        bpy.data.objects.remove(floor)
    if len(built) > 1:
        game_view(built, folder, roots)


def biome(name):
    """Ground a model is shown on."""
    for color, words in {"snow": ("Snow", "Ice"), "water": ("Fishing",), "sand": ("Chest", "Shipwreck")}.items():
        if any(word in name for word in words):
            return color
    return "grass"


def game_view(built, folder, roots):
    """Everything together from 26 m, the way the player sees it. Columns are sorted by the ground they stand on."""
    rows, deep = 3, 5.6
    columns = []
    for ground_color in ("grass", "snow", "sand", "water"):
        names = [n for n in built if biome(n) == ground_color]
        columns += [names[i:i + rows] for i in range(0, len(names), rows)]
    step = min(29 / len(columns), 7.0)
    right, away = np.array([-0.7071, 0.7071]), np.array([-0.7071, -0.7071])
    for c, names in enumerate(columns):
        x = (c - (len(columns) - 1) / 2) * step
        for r, name in enumerate(names):
            place(built[name], *(right * x + away * ((r - 1) * deep - 1.0)))
            for obj in built[name]:
                obj.hide_render = False
        color = biome(names[0])
        corners = [right * (x + s * step / 2) + away * d for d in (-60, 60) for s in (-1, 1)]
        part = geo.Part("strip", [[(*corners[0], 0), (*corners[1], 0)], [(*corners[2], 0), (*corners[3], 0)]],
                        closed=False, color=color)
        part.outside = (0, 0, 1)
        geo.build("Strip", [part], scene.flat_material("Strip", color, 0.0))
    for root in roots:
        root.location = (*(right * step * 0.5 - away * 4.2), 0)
    scene.game_camera((0, 0, 0), 26)
    scene.render(os.path.join(folder, "game_camera.png"), 1920, 1080)

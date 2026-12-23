"""Renders the icons of the buildings for the interface: 256 x 256 pixels, transparent background.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Buildings/icons.py -- --out Assets/_Project/Art/Buildings/Icons

The interface shows them about 40 pixels big on a navy panel, so every icon is a simplified building with a few
big shapes, light edges and the angle and the sun of the game.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import bpy
import numpy as np

from lib import export, palette, scene, textures
from lib.geometry import tilt
from Buildings.parts import FRONT, LEFT, OPEN, box, gable_roof, log, moved, turn
from Nature import kit, showcase

SIZE = 256


def workshop():
    """Open shed with a striped roof and an oversized hammer in front of it."""
    pieces = [box((0, 0, 0.10), (3.7, 3.0, 0.24), "stone_light", 0.06)]
    for x in (-1.5, 1.5):
        for y, top in ((-1.1, 2.1), (0.9, 2.9)):
            pieces.append(box((x, y, top / 2 + 0.1), (0.34, 0.34, top), "wood", 0.05))
    slope = np.array([0, 2.6, 1.05]) / np.hypot(2.6, 1.05)
    lie = np.stack([slope, (-1, 0, 0), np.cross(slope, (-1, 0, 0))], axis=1)
    for k, x in enumerate(np.linspace(-1.68, 1.68, 7)):
        pieces.append(box((x, -0.1, 2.75), (3.3, 0.53, 0.20), "wood_cut" if k % 2 == 0 else "wood", 0.05, lie))
    pieces.append(box((-0.2, 0.55, 1.0), (2.2, 0.9, 0.24), "wood_light", 0.05))
    for x in (-1.1, 0.7):
        pieces.append(box((x, 0.55, 0.5), (0.28, 0.7, 0.9), "wood", 0.05))
    # the hammer faces the camera
    hammer = [box((0, -0.15, 0), (0.30, 2.1, 0.26), "wood_light", 0.07), box((0, 0.98, 0), (1.32, 0.62, 0.56), "metal", 0.10),
              box((0.52, 0.98, 0), (0.30, 0.74, 0.68), "metal", 0.09)]
    view = turn(-45) @ FRONT @ tilt((1, 0, 0), -38) @ turn(-32)
    pieces += moved(hammer, view * 1.12, (1.50, 1.70, 1.22))
    return pieces, []


def shelter():
    """Log cabin with a big door and a glowing window."""
    wall, half, top = 1.45, 1.95, 1.95
    pieces = [box((0, 0, 0.10), (3.5, 3.4, 0.24), "stone_light", 0.06)]
    for k in range(4):
        z = 0.45 + 0.44 * k
        for side in (-1, 1):
            pieces += log((side * wall, -1.7, z), (side * wall, 1.65, z), 0.245, ("wood", "wood_light")[k % 2], columns=9)
            pieces += log((-1.75, side * 1.35, z + 0.2), (1.75, side * 1.35, z + 0.2), 0.245, ("wood_light", "wood")[k % 2], columns=9)
    for k in range(3):
        z = 2.25 + 0.42 * k
        reach = (3.72 - z - 0.22) / ((3.85 - top) / half)
        pieces += log((-reach, 1.35, z), (reach, 1.35, z), 0.245, ("wood", "wood_light")[k % 2], columns=9, ends=(OPEN, OPEN))
    pieces += moved(gable_roof(half, top, 3.85, -1.95, 1.75, 4, 1.0, ("wood_dark", "wood_dark", "hat_dark"), 5, "wood_cut", thick=0.16), turn(-90))
    pieces += moved([box((0, 0.95, 0.08), (0.95, 1.7, 0.18), "satchel", 0.05), box((0, 1.86, 0.12), (1.45, 0.24, 0.30), "wood_cut", 0.05)]
                    + [box((s * 0.60, 0.95, 0.12), (0.24, 1.8, 0.28), "wood_cut", 0.05) for s in (-1, 1)], FRONT, (0, 1.58, 0.2))
    at = (wall + 0.22, 0.1, 1.22)
    pieces += moved([box((0, 0, 0.0), (1.15, 0.95, 0.20), "wood_cut", 0.05)], LEFT, at)
    return pieces, moved([box((0, 0, 0.10), (0.80, 0.62, 0.12), "wood_cut", 0.02)], LEFT, at)


# name: (function returning pieces and glowing pieces, middle of the picture above the ground, height of the picture in metres)
ICONS = {"Icon_Workshop": (workshop, 1.36, 5.5), "Icon_Shelter": (shelter, 1.60, 5.9)}
GLOW = "#FFD98A"      # lit windows, the same colour as M_WarmGlow in Unity


def main():
    options = export.arguments(__doc__)
    scene.reset()
    picture = os.path.join(bpy.app.tempdir, "Palette.png")
    textures.save_palette(picture)
    material = scene.textured_material(kit.MATERIAL, picture)
    glow = scene.flat_material("Glow", GLOW)
    shader = glow.node_tree.nodes["Principled BSDF"].inputs
    shader["Base Color"].default_value = (0, 0, 0, 1)
    shader["Emission Color"].default_value, shader["Emission Strength"].default_value = (*palette.linear(GLOW), 1), 1.0
    showcase.light()
    bpy.context.scene.render.film_transparent = True
    bpy.context.scene.render.image_settings.color_mode = "RGBA"
    for name, (make, middle, height) in ICONS.items():
        pieces, lit = make()
        objects = [kit.model(name, pieces, material)] + ([kit.model("Glow", lit, glow)] if lit else [])
        scene.card_camera(135, middle, height, pitch=34)
        scene.render(os.path.join(options.out, name + ".png"), SIZE, SIZE, samples=128)
        for obj in objects:
            bpy.data.objects.remove(obj)


if __name__ == "__main__":
    main()

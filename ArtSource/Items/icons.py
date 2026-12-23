"""Renders the icons of all items for the interface: 256 x 256 pixels, transparent background.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Items/icons.py -- --out Assets/_Project/Art/Items/Icons

Option: --only Icon_Wood,Icon_Fish renders just these.

The interface shows them about 40 pixels big on a navy tile, so the tools here are stouter than the ones in the
hand. The camera angle and the sun are the same for every icon and match the icons of the buildings.
Shapes are laid out the way they appear in the picture: X to the right, Y up, Z towards the player.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import bpy
import numpy as np

from lib import export, geometry as geo, scene, textures
from lib.geometry import Part, TAU, tilt, unit
from Items import items
from Items.items import at
from Nature import kit, showcase
from Nature.kit import board, lathe, leaf, limb, puff, rock

SIZE, FILL = 256, 0.95      # pixels, and the share of the picture taken by the item
ANGLE, PITCH = 135, 34      # degrees, the same as in ArtSource/Buildings/icons.py
UP = np.array([0.0, 1.0, 0.0])


# --- tools ---------------------------------------------------------------------------------------------

def laid(pieces, lean=52, roll=-24):
    """Tool lying diagonally like on the character card: head at the upper right, blade to the right.

    roll: how far the tool is turned around its shaft, which shows how thick it is.
    """
    a = np.radians(lean)
    along, forward = np.array([np.cos(a), np.sin(a), 0]), np.array([np.sin(a), -np.cos(a), 0])
    turn = np.stack([np.cross(along, forward), -forward, along], axis=1)
    return moved(pieces, tilt(along, roll) @ turn)


def moved(pieces, matrix=None, offset=(0, 0, 0)):
    return [piece.moved(matrix, offset) for piece in pieces]


def stout(bend, thick, short, pivot=0.45):
    """The same shaft, thicker and shorter below the pivot."""
    return [(z if z > pivot else pivot - (pivot - z) * short, f * (1 if z > pivot else short), r * thick) for z, f, r in bend]


def bigger(head, scale, middle=0.556, thick=1.5):
    return [(*(f * scale for f in row[:3]), *(middle + (z - middle) * scale for z in row[3:5]), row[5] * thick) for row in head]


def axe():
    return laid(items.axe(stout(items.AXE, 1.75, 0.80), bigger(items.AXE_HEAD, 1.42)))


def sturdy_axe():
    bend = stout(items.STURDY_AXE, 1.75, 0.80)
    head = bigger(items.STURDY_AXE_HEAD, 1.34)
    return laid(items.sturdy_axe(bend, head, cloth=(-0.17, 0.41, 3, 0.105), layer=0.020, collar=0.405, pommel=-0.215))


def pickaxe():
    return laid(items.pickaxe(stout(items.PICKAXE, 1.75, 0.80), reach=0.44, thick=1.75, lashing=(0.35, 0.50)), 52)


def rod(bend, color, bands, wrap, wheel, line):
    """Fishing rod with thick line, a big bobber and the line hanging straight down in the picture."""
    lean, roll = 47, 14
    a = np.radians(lean)
    down = at(np.cos(a), -np.sin(a))
    tip = at(bend[-1][1] + 0.01, bend[-1][0])
    pieces = [items.shaft(bend, color, 8, 14, tip=True), items.cord(bend, *wrap, "bedroll", 0.014, 8)]
    pieces += [items.band(bend, up, 0.075, "metal", 0.016, 8) for up in bands]
    pieces += items.reel(*wheel, "metal", "metal_dark", 18)
    start = at(wheel[1] + wheel[2] * 0.6, wheel[0] + wheel[2] * 0.7)
    pieces.append(limb([start, *line, tip], [0.013] * (len(line) + 2), "fur", 5, 16, tip=False))
    pieces += items.tackle(tip, 0.25, 0.078, down, 0.013, 2.0, 7)
    return laid(pieces, lean, roll)


def old_rod():
    bend = [(-0.30, 0.02, 0.058), (-0.10, 0.0, 0.050), (0.20, -0.045, 0.042), (0.48, -0.045, 0.036), (0.70, 0.03, 0.031), (0.86, 0.17, 0.026)]
    return rod(bend, "wood", (), (0.17, 0.29, 2), (0.02, 0.135, 0.100, 0.09), [at(0.09, 0.36), at(0.035, 0.50), at(0.10, 0.70)])


def sturdy_rod():
    bend = [(-0.42, 0.0, 0.070), (-0.20, 0.0, 0.058), (0.30, 0.0, 0.052), (0.70, 0.0, 0.044), (0.98, 0.0, 0.038)]
    return rod(bend, "wood_dark", (0.42, 0.72, -0.36), (0.13, 0.29, 3), (-0.06, 0.165, 0.130, 0.11), [at(0.075, 0.42), at(0.065, 0.72)])


# --- resources -----------------------------------------------------------------------------------------

def log(at_, radius, length):
    """Log lying along Z: bark around and rings on the end that faces the player."""
    n = 14
    rough = lambda row, a: (1 + 0.035 * np.sin(a * 4 + row), np.zeros(n))
    rings = [(0.94, "wood_cut"), (0.66, "wood_light"), (0.52, "wood_cut"), (0.26, "wood_light")]
    pieces = [lathe([(0.0, 0), (radius * 0.96, 0), (radius, 0.03), (radius, length - 0.03), (radius * 0.93, length), (radius * 0.80, length)], "wood", n, wave=rough)]
    for k, (r, color) in enumerate(rings):
        pieces.append(lathe([(radius * r, length + 0.004 * k), (0.0, length + 0.004 * (k + 1))], color, n))
    return moved(pieces, None, at_)


def wood():
    pieces = log((-0.215, 0, 0.04), 0.21, 0.95) + log((0.215, 0, -0.06), 0.21, 0.95) + log((0.0, 0.365, 0.0), 0.21, 0.95)
    return moved(pieces, tilt((1, 0, 0), 20) @ tilt((0, 1, 0), -38))


def stone():
    lie = tilt((1, 0, 0), -90 + PITCH)      # rocks are modelled standing on the ground
    big = rock((1.0, 0.85, 0.80), 11, "stone_light", "metal", 9, 0.06, 0)
    small = rock((0.62, 0.55, 0.46), 4, "stone", "stone_light", 9, 0.05, 0).moved(None, (0.44, -0.42, 0))
    tiny = rock((0.44, 0.42, 0.34), 7, "stone", "stone_light", 8, 0.04, 0).moved(None, (-0.42, -0.42, 0))
    return moved([big, small, tiny], lie)


def fiber():
    """Sheaf of dry grass tied with cord."""
    random = np.random.default_rng(3)
    pieces = []
    for k in range(26):
        layer = k % 3 - 1
        spread = (k / 25 * 2 - 1) * 0.92
        root = np.array([spread * 0.10, 0.0, layer * 0.07])
        top = np.array([spread * 0.50, 0.62 - 0.20 * spread ** 2 + random.uniform(-0.07, 0.07), layer * 0.13 + 0.05])
        bottom = np.array([-spread * 0.26, -0.46 + 0.05 * abs(spread), layer * 0.10])
        color = ("thatch", "grass_dry", "wood_cut")[k * 2 % 3]
        pieces.append(limb([bottom, root * 0.8 + [0, -0.1, 0], root + [0, 0.08, 0], (root + top) / 2 + [0, 0.10, 0], top],
                           [0.034, 0.034, 0.034, 0.040, 0.012], color, 5, 7, foot=True))
    tie = lathe([(0.10, -0.085), (0.165, -0.06), (0.175, -0.035), (0.155, 0.0), (0.175, 0.035), (0.165, 0.06), (0.10, 0.085)], "satchel", 12, axis=UP)
    tie.grid[..., 2] *= 0.85
    knot = puff((0.07, -0.01, 0.15), (0.055, 0.060, 0.045), "satchel", 6, 8)
    ends = [limb([(0.07, -0.02, 0.17), (0.07 + dx, -0.16, 0.20), (0.07 + dx * 1.7, -0.27, 0.19)], [0.026, 0.026, 0.022], "satchel", 5, 5) for dx in (-0.04, 0.09)]
    return moved(pieces + [tie, knot, *ends], tilt((0, 0, 1), -16))


def fish():
    """Plump fish with a light belly, a big tail and a round eye."""
    t = np.linspace(0, 1, 15)
    tall = geo.curve([(0, 0.02), (0.08, 0.13), (0.30, 0.245), (0.55, 0.215), (0.82, 0.085), (1, 0.060)], t)
    x = t * 1.05 - 0.55
    grid = geo.loft(np.stack([x, 0.02 * np.sin(t * 5), t * 0], axis=1), (0, 1, 0), (0, 0, 1), tall, tall * 0.62, 16)
    grid = np.concatenate([np.broadcast_to(grid[0].mean(axis=0) - [0.02, 0, 0], (1, 16, 3)), grid, np.broadcast_to(grid[-1].mean(axis=0), (1, 16, 3))])
    # around the body: 0 is the back, columns 5 to 11 are the belly
    back = np.concatenate([grid[:, 10:], grid[:, :7]], axis=1)
    belly = grid[:, 6:11]
    body = [Part("back", back, closed=False, color="ice_deep"), Part("belly", belly, closed=False, color="snow")]

    def fin(points, color="water", thick=0.045):
        """Flat fin with a soft edge. points: its outline in the picture."""
        p = np.array([(*q, 0.0) for q in points])
        middle = p.mean(axis=0)
        inner = middle + (p - middle) * 0.80
        rows = [np.broadcast_to(middle + [0, 0, -thick / 2], p.shape), inner + [0, 0, -thick / 2], p, inner + [0, 0, thick / 2],
                np.broadcast_to(middle + [0, 0, thick / 2], p.shape)]
        return Part("fin", np.array(rows), color=color)

    tail = fin([(0.42, 0.05), (0.60, 0.22), (0.80, 0.33), (0.76, 0.12), (0.70, 0.0), (0.76, -0.12), (0.80, -0.33), (0.60, -0.22), (0.42, -0.05)], "water_shallow", 0.07)
    top = fin([(-0.28, 0.20), (-0.16, 0.36), (0.02, 0.38), (0.16, 0.28), (0.22, 0.15), (0.0, 0.18)], "water_shallow", 0.07)
    low = fin([(-0.05, -0.18), (0.02, -0.34), (0.16, -0.33), (0.20, -0.15)], "water_shallow", 0.07)
    side = fin([(-0.12, 0.02), (0.06, 0.09), (0.14, 0.0), (0.07, -0.11), (-0.10, -0.06)], "water_shallow", 0.05).moved(tilt((0, 1, 0), 18), (0.02, -0.03, 0.165))
    eye = [puff((-0.385, 0.055, 0.095), (0.062, 0.062, 0.040), "snow", 7, 10), puff((-0.395, 0.055, 0.125), (0.036, 0.038, 0.025), "eye", 6, 9)]
    return moved(body + [tail, top, low, side, *eye], tilt((0, 0, 1), 27) @ tilt((0, 1, 0), 14))


# --- satchel and bedroll -------------------------------------------------------------------------------

def satchel_pack():
    """Leather bag with a buckle and a strap, and the rolled blanket, side by side like on the character card."""
    bag = [board((0.56, 0.46, 0.24), "satchel", 0.06), board((0.62, 0.31, 0.29), "wood", 0.05).moved(None, (0, 0.12, 0.01)),
           board((0.13, 0.24, 0.05), "strap", 0.015).moved(None, (0, -0.05, 0.165)), board((0.13, 0.11, 0.05), "metal", 0.02).moved(None, (0, -0.05, 0.185))]
    loop = [(-0.27, 0.10, 0), (-0.27, 0.36, 0), (-0.17, 0.60, 0), (0.0, 0.68, 0), (0.17, 0.60, 0), (0.27, 0.36, 0), (0.27, 0.10, 0)]
    bag.append(limb(loop, [0.044] * 7, "wood", 8, 20, flat=0.62, tip=False))
    bag = moved(bag, tilt((0, 0, 1), 7) @ tilt((1, 0, 0), 14) @ tilt((0, 1, 0), 22), (-0.33, -0.17, 0.1))

    radius, length, n = 0.205, 0.80, 14
    roll = [lathe([(0.0, 0), (radius * 0.9, 0), (radius, 0.03), (radius, length - 0.03), (radius * 0.94, length), (radius * 0.8, length)], "bedroll", n)]
    for k, (r, color) in enumerate([(0.95, "bedroll"), (0.74, "fur_shade"), (0.60, "bedroll"), (0.38, "fur_shade"), (0.24, "bedroll")]):
        roll.append(lathe([(radius * r, length + 0.005 * k), (0.0, length + 0.005 * (k + 1))], color, n))
    for z in (0.20, 0.58):
        roll.append(lathe([(radius * 0.95, z - 0.055), (radius + 0.024, z - 0.045), (radius + 0.024, z + 0.045), (radius * 0.95, z + 0.055)], "strap", n))
    carry = [(0.0, -radius, 0.20), (0.0, -radius - 0.17, 0.27), (0.0, -radius - 0.20, 0.39), (0.0, -radius - 0.17, 0.51), (0.0, -radius, 0.58)]
    roll.append(limb(carry, [0.036] * 5, "strap", 6, 10, tip=False))
    roll = moved(roll, tilt((0, 0, 1), -24) @ tilt((0, 1, 0), 62), (-0.02, 0.31, -0.24))
    return bag + roll


# --- rendering -----------------------------------------------------------------------------------------

ICONS = {"Icon_Wood": wood, "Icon_Stone": stone, "Icon_Fiber": fiber, "Icon_Fish": fish, "Icon_Axe": axe, "Icon_OldRod": old_rod,
         "Icon_SatchelPack": satchel_pack, "Icon_Pickaxe": pickaxe, "Icon_SturdyRod": sturdy_rod, "Icon_SturdyAxe": sturdy_axe}


def view():
    """Directions of the picture in the scene, as columns: right, up and towards the player."""
    a, p = np.radians(ANGLE), np.radians(PITCH)
    out = np.array([np.sin(a) * np.cos(p), -np.cos(a) * np.cos(p), np.sin(p)])
    right = unit(np.cross((0, 0, 1), out))
    return np.stack([right, np.cross(out, right), out], axis=1)


def main():
    options = export.arguments(__doc__, only=("", "comma separated names; every icon when empty"))
    scene.reset()
    picture = os.path.join(bpy.app.tempdir, "Palette.png")
    textures.save_palette(picture)
    material = scene.textured_material(kit.MATERIAL, picture)
    showcase.light()
    axes = view()
    scene.sun(axes @ (-0.6, -0.35, 0.55), 2.2, (0.80, 0.90, 1.0), 6)      # light from behind lifts dark edges off the navy tile
    settings = bpy.context.scene.render
    settings.film_transparent, settings.image_settings.color_mode = True, "RGBA"
    for name in [n for n in options.only.split(",") if n] or ICONS:
        obj = kit.model(name, moved(ICONS[name](), axes), material)
        points = np.array([v.co[:] for v in obj.data.vertices]) @ axes
        low, high = points.min(axis=0), points.max(axis=0)
        obj.location = -(axes @ ((low + high) / 2))
        camera = scene.card_camera(ANGLE, 0, max(high[:2] - low[:2]) / FILL, PITCH)
        scene.render(os.path.join(options.out, name + ".png"), SIZE, SIZE, samples=128)
        bpy.data.objects.remove(camera)
        bpy.data.objects.remove(obj)


if __name__ == "__main__":
    main()

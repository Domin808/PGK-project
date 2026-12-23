"""Builds the workshop, the shelter and the building site as FBX files for Unity.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Buildings/buildings.py -- --out Assets/_Project/Art/Buildings/Models

Options: --previews <folder> [--hero <folder with Hero.fbx>] renders every model, --only Shelter_L2 builds just this one.
Every level is one function in MODELS. To add one, write a function that returns pieces and register it.

Units are metres and zero lies on the ground in the middle. The entrance faces +Y in Blender, which is -Z in Unity.
The game camera never turns and sees the +Y and +X sides, so everything that tells the levels apart is there.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import numpy as np

from lib.geometry import Part, TAU, tilt
from Buildings import parts
from Buildings.parts import BACK, DEEP, FRONT, LEFT, OPEN, PLAIN, RIGHT, ROUND, beam, box, gable_roof, log, masonry, moved, pad, turn
from Nature import showcase
from Nature.kit import Solid, lathe, leaf, limb, puff, rock

OVERHANG, HEAD = 0.4, 1.4      # how far a roof may stick out of the footprint and how low that may start


# --- workshop ------------------------------------------------------------------------------------------

def stump(x, y, height=0.46, radius=0.27):
    ring = lambda k, a: (1 + 0.05 * np.sin(3 * a + 1), np.zeros_like(a))
    side = [(radius * 1.35, DEEP), (radius * 1.25, 0.02), (radius * 1.02, height * 0.5), (radius, height - 0.03)]
    return [lathe(side, "bark", 10, (x, y, 0), wave=ring),
            lathe([(radius, height - 0.03), (radius * 0.9, height), (0.0, height + 0.005)], "wood_cut", 10, (x, y, 0), wave=ring)]


def workshop_l1():
    """A table under a lean-to of branches, a stump with an axe and a few tools."""
    pieces = pad(1.98, 1.48, 0.05, "path", 3)
    posts = [((-1.62, -1.12), 1.72), ((1.55, -1.18), 1.62), ((-1.58, 0.30), 2.28), ((1.60, 0.24), 2.22)]
    for k, ((x, y), height) in enumerate(posts):
        lean = 0.05 * (-1) ** k
        pieces.append(limb([(x, y, DEEP), (x + lean, y, 0.8), (x, y, height + 0.16)], [0.10, 0.085, 0.07], "bark", 6, 4))
    pieces.append(limb([(-1.95, 0.32, 2.24), (0, 0.29, 2.30), (1.95, 0.24, 2.20)], [0.07, 0.085, 0.07], "bark", 6, 4, foot=True))
    pieces.append(limb([(-1.95, -1.12, 1.68), (1.95, -1.18, 1.62)], [0.075, 0.065], "bark", 6, 2, foot=True))
    # branches side by side, light and dark, with uneven ends
    random = np.random.default_rng(8)
    colors = ("wood", "wood_light", "wood", "bark", "wood_light", "wood", "wood_light")
    for k, x in enumerate(np.linspace(-1.86, 1.86, 15)):
        front, back = 0.78 + random.uniform(-0.14, 0.14), -1.52 - random.uniform(0, 0.14)
        height = lambda y: 2.36 + (y - 0.3) * 0.41 + 0.03 * (k % 2)
        skew = random.uniform(-0.05, 0.05)
        pieces += log((x + skew, front, height(front)), (x - skew, back, height(back)), 0.115 + random.uniform(-0.012, 0.015),
                      colors[k % 7], columns=6)
    # spruce boughs on the back half keep the rain out
    for k in range(16):
        x = -1.75 + 3.5 * (k % 8) / 7 + random.uniform(-0.1, 0.1)
        y = -0.62 if k < 8 else -0.02
        z = 2.50 + (y - 0.3) * 0.41
        tip = (x + random.uniform(-0.12, 0.12), y - 0.95, z - 0.34)
        pieces.append(leaf((x, y, z), tip, 0.60, ("spruce", "spruce_dark", "spruce")[k % 3], 0.10, 4, 0.22))
    for y in (-0.55, 0.05):
        pieces.append(limb([(-1.9, y, 2.56 + (y - 0.3) * 0.41), (1.9, y, 2.54 + (y - 0.3) * 0.41)], [0.05, 0.045], "bark", 5, 2, foot=True))

    # table: thick light boards on trestles
    for k, y in enumerate((0.56, 0.86, 1.16)):
        pieces.append(box((-0.42 + 0.03 * k, y, 0.86), (2.0 - 0.08 * (k == 1), 0.28, 0.10), ("wood_light", "wood_cut", "wood_light")[k], 0.03))
    for x in (-1.22, 0.38):
        pieces.append(limb([(x, 0.52, DEEP * 0.2), (x, 0.66, 0.82)], [0.075, 0.075], "wood_dark", 6, 2))
        pieces.append(limb([(x, 1.20, DEEP * 0.2), (x, 1.06, 0.82)], [0.075, 0.075], "wood_dark", 6, 2))
        pieces.append(beam((x, 0.5, 0.42), (x, 1.22, 0.42), 0.08, 0.10, "wood_dark"))
    pieces += moved(parts.saw(1.0), turn(72), (-0.72, 0.92, 0.945))
    pieces += moved(parts.hammer(0.62), turn(-28), (0.22, 0.86, 0.99))

    # stump with an axe
    pieces += stump(1.32, 0.86)
    pieces += moved(parts.axe(0.95), turn(20) @ tilt((1, 0, 0), 90) @ tilt((0, 0, 1), 152), (1.42, 0.90, 0.80))
    for x, y, z in ((1.62, -0.25, 0.14), (1.62, -0.52, 0.14), (1.62, -0.385, 0.36)):
        pieces += log((x + 0.30, y, z), (x - 0.75, y, z), 0.135, "bark")
    return pieces


def workshop_l2():
    """A real workshop: stone floor, squared timber, a plank roof, a vice, a grindstone and a wall of tools."""
    pieces = [box((0, 0, (DEEP + 0.16) / 2), (3.96, 2.96, 0.16 - DEEP), "stone_dark", 0.05)]
    floor = masonry(3.86, 2.86, 5, ("stone_light", "stone", "stone_light"), 5, 0.72, depth=0.06)
    pieces += moved(floor, offset=(-1.93, -1.43, 0.155))
    base = 0.18

    frame = "wood_dark"
    for x in (-1.72, 1.72):
        for y, height in ((-1.22, 2.05), (0.62, 2.82)):
            pieces.append(box((x, y, (base + height) / 2), (0.24, 0.24, height - base), frame, 0.035))
            pieces.append(box((x, y, base + 0.08), (0.38, 0.38, 0.20), "stone_light", 0.05))
        pieces.append(beam((x, -1.62, 1.98), (x, 1.02, 3.08), 0.20, 0.22, frame, "wood_cut"))
    pieces.append(beam((-1.96, 0.62, 2.72), (1.96, 0.62, 2.72), 0.22, 0.24, frame, "wood_cut"))
    pieces.append(beam((-1.96, -1.22, 1.98), (1.96, -1.22, 1.98), 0.20, 0.22, frame, "wood_cut"))
    for side in (-1, 1):
        pieces.append(beam((side * 1.66, 0.64, 2.12), (side * 1.12, 0.64, 2.66), 0.15, 0.15, frame))

    # roof boards run down the slope, so it never looks like the roof of a house
    slope = np.array([0, 2.62, 1.09]) / np.hypot(2.62, 1.09)
    lie = np.stack([slope, (-1, 0, 0), np.cross(slope, (-1, 0, 0))], axis=1)
    middle = np.array([0, -0.30, 2.67])
    pieces.append(box(middle - np.cross(slope, (-1, 0, 0)) * 0.06, (2.95, 4.20, 0.05), "wood_dark", 0, lie))      # keeps the light out
    random = np.random.default_rng(4)
    for k, x in enumerate(np.linspace(-1.98, 1.98, 12)):
        shift = random.uniform(-0.05, 0.05)
        color = ("wood_light", "wood", "wood_light", "wood_light", "wood")[k % 5]
        pieces.append(box(middle + slope * shift + [x, 0, 0.03 * (k % 2)], (3.05, 0.372, 0.10), color, 0.03, lie))
    for share in (-0.40, 0.42):
        pieces.append(box(middle + slope * 3.05 * share + np.array([0, 0, 0.115]), (0.17, 4.34, 0.08), frame, 0.025, lie))

    # workbench with a vice
    pieces.append(box((-0.52, 0.98, 1.02), (2.20, 0.80, 0.16), "wood_cut", 0.04))
    pieces.append(box((-0.52, 0.98, 0.90), (2.06, 0.66, 0.12), "wood", 0.02))
    for x in (-1.40, 0.36):
        for y in (0.74, 1.22):
            pieces.append(box((x, y, (base + 0.86) / 2), (0.17, 0.17, 0.86 - base), "wood", 0.03))
    pieces.append(box((-0.52, 0.98, 0.44), (1.86, 0.52, 0.09), "wood_light", 0.025))
    pieces.append(box((-1.0, 0.98, 0.62), (0.50, 0.38, 0.28), "satchel", 0.04))
    pieces += vice(-1.22, 1.00, 1.10)
    pieces += moved(parts.hammer(0.66, (0.38, 0.19, 0.18)), turn(-35), (0.12, 1.02, 1.19))
    pieces.append(box((-0.42, 0.92, 1.14), (0.62, 0.24, 0.10), "wood_light", 0.03, turn(14)))

    # tools hang on the sunny side, where the camera always sees them
    for k, z in enumerate((0.80, 1.16, 1.52)):
        pieces.append(box((1.76, -0.32, z), (1.62, 0.34, 0.08), ("wood_light", "wood_cut", "wood_light")[k], 0.025, LEFT))
    rack = [(parts.saw(0.95), -0.98, 0), (parts.axe(0.92), -0.52, 0), (parts.pickaxe(0.92), 0.08, 0)]
    for tool, y, angle in rack:
        pieces += moved(tool, LEFT @ turn(angle), (1.86, y, 1.16))
    pieces += grindstone(1.36, 1.02, base)
    return pieces


def vice(x, y, z):
    """Oversized on purpose: this is what the second level is about."""
    return [box((x, y - 0.04, z + 0.07), (0.34, 0.40, 0.14), "metal_dark", 0.03),
            box((x, y - 0.06, z + 0.25), (0.40, 0.17, 0.26), "metal_dark", 0.035),
            box((x, y + 0.17, z + 0.25), (0.40, 0.14, 0.26), "metal", 0.035),
            limb([(x, y + 0.20, z + 0.20), (x, y + 0.42, z + 0.20)], [0.05, 0.05], "metal", 6, 2),
            limb([(x - 0.19, y + 0.40, z + 0.20), (x + 0.19, y + 0.40, z + 0.20)], [0.032, 0.032], "metal", 5, 2, foot=True)]


def grindstone(x, y, z):
    """Stone wheel in a wooden stand."""
    wheel = [(0.0, -0.10), (0.36, -0.10), (0.41, -0.06), (0.41, 0.06), (0.36, 0.10), (0.0, 0.10)]
    pieces = [lathe(wheel, "stone_light", 14, (x, y, z + 0.62), (0.94, 0.34, 0)), ]
    away = np.array([0.94, 0.34, 0]) / np.linalg.norm([0.94, 0.34, 0])
    side = np.array([-away[1], away[0], 0])
    middle = np.array([x, y, z])
    for s in (-1, 1):
        for w in (-1, 1):
            pieces.append(beam(middle + away * s * 0.19 + side * w * 0.30, middle + away * s * 0.19 + [0, 0, 0.68], 0.08, 0.10, "wood"))
    axle = middle + [0, 0, 0.62]
    pieces.append(limb([axle - away * 0.26, axle + away * 0.34], [0.045, 0.045], "metal_dark", 6, 2, foot=True))
    return pieces


# --- shelter ---------------------------------------------------------------------------------------------

def shelter_l1():
    """A frame of branches covered with dry leaves and grass, a warm bed inside and a ring of stones for a fire."""
    pieces = pad(1.92, 1.92, 0.05, "path", 9, 3.2)
    back, front, half, top = -1.62, 0.72, 1.62, 2.12
    for side in (-1, 1):      # solid panels under the leaves
        for y in (back + 0.06, front):
            foot, tip = np.array([side * (half + 0.10), y, DEEP * 0.25]), np.array([side * -0.24, y, top + 0.34])
            pieces.append(limb([foot, tip], [0.095, 0.065], "bark", 6, 2))
        slope = np.array([-side * half, 0, top])
        slope = slope / np.linalg.norm(slope)
        lie = np.stack([slope, (0, side, 0), np.cross(slope, (0, side, 0))], axis=1).astype(float)
        pieces.append(box((side * half / 2, (back + front) / 2, top / 2), (np.hypot(half, top), front - back - 0.1, 0.10), "mud", 0, lie))
    pieces.append(limb([(0, back - 0.22, top + 0.02), (0, front + 0.34, top + 0.06)], [0.085, 0.08], "bark", 6, 2, foot=True))
    # back wall
    corners = [(x, back + y, z) for y in (0.08, 0.12) for x, z in ((-half, 0), (half, 0), (0, top))]
    pieces.append(Solid(corners, [[0, 1, 2], [5, 4, 3]], ["mud", "mud"]))

    random = np.random.default_rng(12)
    colors = (("wood", "satchel", "wood", "thatch"), ("thatch", "wood_light", "thatch", "wood"),
              ("grass_dry", "thatch", "wood_light", "thatch"), ("thatch", "grass_dry", "moss", "grass_dry"))
    for side in (-1, 1):
        slope = np.array([side * half, 0, -top]) / np.hypot(half, top)
        out = np.array([side * top, 0, half]) / np.hypot(half, top)
        for row in range(4):
            count = 7
            for k in range(count):
                y = back + 0.10 + (front - back - 0.2) * (k + 0.5 * (row % 2)) / (count - 0.5)
                start = np.array([0, y, top]) + slope * (1.72 - 0.56 * row) + out * (0.10 + 0.02 * row)
                end = start + slope * random.uniform(0.92, 1.06) + out * 0.03 + np.array([0, random.uniform(-0.10, 0.10), 0])
                end[2] = max(end[2], 0.02)
                pieces.append(flat_leaf(start, end, out, 0.54, colors[row][(k * 3 + row) % 4]))
    for side in (-1, 1):      # branches hold the leaves down
        out = np.array([side * top, 0, half]) / np.hypot(half, top)
        for y in (-1.05, 0.05):
            at = lambda s, lift: np.array([side * half * s, y + 0.2 * s, top * (1 - s)]) + out * lift
            pieces.append(limb([at(-0.02, 0.27), at(0.5, 0.29), at(0.98, 0.24)], [0.05, 0.055, 0.045], "bark", 5, 3, foot=True))

    # bed, with the pillow at the entrance, because the camera cannot look any deeper
    pieces.append(box((0.05, -0.16, 0.15), (1.00, 1.66, 0.20), "canvas", 0.06))
    pieces.append(box((0.05, 0.44, 0.31), (0.78, 0.36, 0.18), "bedroll", 0.07))
    pieces.append(box((0.05, -0.36, 0.25), (1.08, 1.14, 0.14), "shirt", 0.05))
    # fireplace
    spot = lambda angle, radius, z: (0.98 + np.cos(angle) * radius, 1.42 + np.sin(angle) * radius, z)
    for k in range(7):
        pieces.append(puff(spot(k / 7 * TAU + 0.3, 0.36, 0.10), (0.15, 0.13, 0.12), "stone_light" if k % 2 else "stone", 5, 7, 0.06, k))
    for k in range(4):
        a = k / 4 * TAU + 0.5
        pieces += log(spot(a, 0.25, 0.10), spot(a, -0.02, 0.36), 0.055, "wood_dark", "wood_dark", 5, (OPEN, ROUND))
    pieces.append(puff((0.98, 1.42, 0.20), (0.15, 0.15, 0.17), "coat", 5, 7, 0.10, 3))
    return pieces


def flat_leaf(start, end, out, width, color):
    """Broad leaf lying on a slope: a wide body with a pointed lower end and a slightly raised middle."""
    along = end - start
    length = np.linalg.norm(along)
    along = along / length
    side = np.cross(along, out)
    rows = []
    for t, w in ((0.0, 0.55), (0.35, 1.0), (0.72, 0.86), (1.0, 0.0)):
        middle = start + along * length * t
        h = side * width / 2 * w
        rows.append([middle - h, middle + out * 0.07 * (1 - t * 0.6), middle + h, middle - out * 0.05])
    rows[-1] = [end] * 4
    return Part("leaf", np.array(rows), color=color)


def shelter_l2():
    """Log cabin: round logs crossing at the corners, a dark shingle roof, a door, a window and a porch."""
    x0, x1, y0, y1 = -1.62, 1.62, -1.66, 1.30
    radius, step, base, courses = 0.165, 0.295, 0.30, 8
    pieces = [box((0, (y0 + y1) / 2, (DEEP + 0.24) / 2), (x1 - x0 + 0.36, y1 - y0 + 0.36, 0.24 - DEEP), "stone_dark", 0.04)]
    for wall, at, wide in ((LEFT, (x1 + 0.17, y0 - 0.17, -0.10), y1 - y0 + 0.34), (FRONT, (x1 + 0.17, y1 + 0.17, -0.10), x1 - x0 + 0.34)):
        pieces += moved(masonry(wide, 0.35, 3, courses=1, stone=0.55, depth=0.06), wall, at)
    walls = ("wood", "wood_light", "wood", "wood", "wood_light", "wood", "wood_light")
    for k in range(courses):
        z = base + radius + k * step
        for x in (x0, x1):
            pieces += log((x, y0 - 0.25, z), (x, y1 + 0.25, z), radius, walls[k % 7], ends=(PLAIN, ROUND))
        if k == courses - 1:
            break
        z += step / 2      # the logs of neighbouring walls lie in turns, as in a real cabin
        color = walls[(k + 3) % 7]
        pieces += log((x0 - 0.25, y0, z), (x1 + 0.25, y0, z), radius, color, ends=(PLAIN, ROUND))
        if z < base + 2.0:
            for side in (-1, 1):
                pieces += log((side * (x1 + 0.25), y1, z), (side * 0.52, y1, z), radius, color, ends=(ROUND, OPEN))
        else:
            pieces += log((x0 - 0.25, y1, z), (x1 + 0.25, y1, z), radius, color)
    # gables
    half = x1 + 0.36
    eave, ridge = base + courses * step - 0.12, 4.02
    slope = (ridge - eave) / half
    for k in range(6):
        z = base + radius + (courses + k - 0.5) * step
        reach = min((ridge - 0.12 - z - radius) / slope, x1 + 0.2)
        if reach > 0.15:
            for y in (y0, y1):
                pieces += log((-reach, y, z), (reach, y, z), radius, walls[(k + 1) % 7], ends=(OPEN, OPEN))
    shakes = ("wood_dark", "wood_dark", "hat_dark", "bark")
    roof = gable_roof(half, eave, ridge, -(y1 + 0.62), -(y0 - 0.44), 6, 0.62, shakes, 21, "wood_light", back=1.5)
    pieces += moved(roof, turn(-90))

    pieces += moved(parts.door(0.92, 1.86, "satchel", "wood_light", 3, "metal", "metal_dark"), FRONT, (0, y1 + 0.14, base))
    # porch: floor, step and two posts under the roof
    for k, y in enumerate((1.56, 1.79)):
        pieces.append(box((0, y, base - 0.08), (3.3, 0.23, 0.12), ("wood_light", "wood")[k], 0.03))
    pieces.append(box((0, 1.62, (DEEP + 0.14) / 2), (3.24, 0.50, 0.14 - DEEP), "stone_dark", 0.03))
    pieces.append(box((0, 1.92, (DEEP + 0.12) / 2), (1.15, 0.16, 0.12 - DEEP), "stone_light", 0.04))
    for side in (-1, 1):
        pieces.append(box((side * 1.54, 1.76, 1.36), (0.17, 0.17, 2.2), "wood_light", 0.03))
    # firewood under the eave, on the side the camera sees
    for k, (y, z) in enumerate([(-1.42 + 0.27 * i, 0.16) for i in range(4)] + [(-1.285 + 0.27 * i, 0.39) for i in range(3)]):
        pieces += log((1.98, y, z), (1.72, y, z), 0.13, "bark", ends=(ROUND, OPEN))

    glass = []
    for wall, at, size in ((LEFT, (x1 + 0.16, 0.30, 1.36), (0.78, 0.74)),):
        framed, glow = parts.window(*size, "wood_cut", "satchel")
        pieces += moved(framed, wall, at)
        glass += moved(glow, wall, at)
    framed, glow = parts.window(0.38, 0.34, "wood_cut")
    pieces += moved(framed, FRONT, (0, y1 + 0.15, 2.68))
    glass += moved(glow, FRONT, (0, y1 + 0.15, 2.68))
    lamp, glow = parts.lantern(-0.92, y1 + 0.36, 1.72)
    return {"Shelter_L2": pieces + lamp, "Shelter_L2_Windows": glass + glow}


def shelter_l3():
    """Stone house: light walls, a blue slate roof, a gabled entrance, warm windows and a tall chimney."""
    x0, x1, y0, y1, base, eave = -1.80, 1.52, -1.72, 1.10, 0.26, 2.62
    middle, half, ridge = (y0 + y1) / 2, (y1 - y0) / 2 + 0.36, 4.30
    slope = (ridge - eave) / half
    wall_top = eave + slope * 0.36 - 0.12
    height = wall_top - base
    mix = ("stone_light", "stone_light", "stone_light", "stone")

    pieces = [box((0.02, 0, (DEEP + base) / 2), (3.84, 3.84, base - DEEP), "stone", 0.05)]
    for wall, at in ((LEFT, (1.93, -1.92, 0)), (FRONT, (1.94, 1.91, 0))):
        pieces += moved(masonry(3.84, base, 8, ("stone", "stone_dark", "stone"), 1, 0.66, depth=0.05), wall, at)
    pieces.append(box(((x0 + x1) / 2, middle, base + height / 2), (x1 - x0, y1 - y0, height), "stone", 0))
    # stones of the four walls; gables rise under the roof
    wide, deep = x1 - x0, y1 - y0
    peak = ridge - 0.16 - base
    gable = lambda z: (max(0.0, (z - height) / slope), deep - max(0.0, (z - height) / slope))
    for wall, x, seed in ((LEFT, x1, 31), (RIGHT, x0, 32)):
        near = y0 if wall is LEFT else y1
        holes = [(deep - 0.72 - 0.42, 0.82, deep - 0.72 + 0.42, 1.66)] if wall is LEFT else []
        pieces += moved(masonry(deep, peak, seed, mix, *((9, 0.60) if wall is LEFT else (5, 1.40)), holes, gable), wall, (x, near, base))
        core = [(0, height - 0.02), (deep, height - 0.02), (deep / 2, peak)]
        pieces.append(Solid([(x, y0 + u, base + v) for u, v in core], [[0, 1, 2] if wall is LEFT else [2, 1, 0]], ["stone"]))
    pieces += moved(masonry(wide, height, 33, mix, 6, 0.62, [(0.10, 0.80, 0.84, 1.62), (0.85, 0, 2.45, 3)]), FRONT, (x1, y1, base))
    pieces += moved(masonry(wide, height, 34, mix, 4, 1.30), BACK, (x0, y0, base))

    # entrance under its own small gable
    e0, e1, front, low, high = -0.98, 0.72, 1.64, 2.42, 3.62
    center, e_half = (e0 + e1) / 2, (e1 - e0) / 2 + 0.28
    e_slope = (high - low) / e_half
    e_top = low + e_slope * 0.28 - 0.10
    pieces.append(box((center, (front + y1) / 2 - 0.1, (base + e_top) / 2), (e1 - e0, front - y1 + 0.2, e_top - base), "stone", 0))
    e_wide, e_height = e1 - e0, high - 0.14 - base
    rise = e_top - base
    narrow = lambda z: (max(0.0, (z - rise) / e_slope), e_wide - max(0.0, (z - rise) / e_slope))
    way_in = [(e_wide / 2 - 0.62, 0, e_wide / 2 + 0.62, 2.05)]
    pieces += moved(masonry(e_wide, e_height, 35, mix, 8, 0.45, way_in, narrow), FRONT, (e1, front, base))
    gable_core = [(e1, front, base + rise - 0.02), (e0, front, base + rise - 0.02), (center, front, base + e_height)]
    pieces.append(Solid(gable_core, [[0, 1, 2]], ["stone"]))
    pieces += moved(masonry(front - y1, rise, 36, mix, 6, 0.6), LEFT, (e1, y1, base))
    pieces += moved(masonry(front - y1, rise, 37, mix, 4, 0.9), RIGHT, (e0, front, base))
    pieces += moved(parts.door(0.86, 1.80, "satchel", "wood_light", 3, "metal", "metal_dark"), FRONT, (center, front + 0.02, base))
    pieces.append(box((center, 1.86, (DEEP + 0.24) / 2), (1.40, 0.26, 0.24 - DEEP), "stone_light", 0.04))

    slate = ("shirt", "shirt", "stone_dark", "shirt", "spruce")
    pieces += moved(gable_roof(half, eave, ridge, x0 - 0.36, x1 + 0.34, 6, 0.60, slate, 41, "wood_light", back=1.8), offset=(0, middle, 0))
    porch = gable_roof(e_half, low, high, -(front + 0.38), -0.45, 4, 0.50, slate, 43, "wood_light", back=1.8, gables=(True, False))
    pieces += moved(porch, turn(-90), (center, 0, 0))

    pieces += chimney(x1 + 0.20, middle - 0.42)

    glass = []
    for wall, at, size in ((LEFT, (x1 + 0.03, y1 - 0.72, base + 1.24), (0.62, 0.66)),
                           (FRONT, (x1 - 0.47, y1 + 0.03, base + 1.21), (0.50, 0.66))):
        framed, glow = parts.window(*size, "wood_cut")
        pieces += moved(framed, wall, at)
        glass += moved(glow, wall, at)
    for x, y in ((1.42, 1.56), (-1.42, 1.50)):      # evergreens in pots
        pieces.append(lathe([(0.17, base - 0.02), (0.23, base + 0.24), (0.19, base + 0.24)], "satchel", 8, (x, y, 0)))
        pieces.append(puff((x, y, base + 0.48), (0.31, 0.31, 0.33), "spruce", 6, 8, 0.07, 5))
    lamp, glow = parts.lantern(center, front + 0.21, 2.50)
    return {"Shelter_L3": pieces + lamp, "Shelter_L3_Windows": glass + glow}


CHIMNEY_TOP = 5.0


def chimney(x, y):
    """Stack of big stones outside the gable wall, wide at the hearth."""
    random = np.random.default_rng(17)
    pieces, z, k = [], DEEP, 0
    while z < CHIMNEY_TOP - 0.24:
        tall = 1.2 if z < 0 else random.uniform(0.36, 0.42)
        tall = min(tall, CHIMNEY_TOP - 0.20 - z)
        wide = 1.02 if z < 1.9 else 0.84 if z < 2.2 else 0.62
        color = ("stone", "stone_light", "stone_light")[k % 3]
        size = np.array([0.50, wide, tall]) + [random.uniform(-0.03, 0.03), random.uniform(-0.05, 0.05), 0]
        if wide > 0.8 and 0 <= z and k % 2:      # two stones side by side
            cut = random.uniform(-0.18, 0.18)
            for a, b, c in ((-size[1] / 2, cut, color), (cut, size[1] / 2, "stone_light" if color == "stone" else "stone")):
                pieces.append(box((x, y + (a + b) / 2, z + tall / 2), (size[0], b - a, tall), c, 0.045))
        else:
            pieces.append(box((x, y, z + tall / 2), size, color, 0.045))
        z, k = z + tall, k + 1
    pieces.append(box((x, y, CHIMNEY_TOP - 0.12), (0.64, 0.78, 0.16), "stone_dark", 0.04))
    pieces.append(box((x, y, CHIMNEY_TOP - 0.02), (0.36, 0.46, 0.10), "mud", 0.03))
    return pieces


# --- building site ----------------------------------------------------------------------------------------

def building_site():
    """Levelled ground marked out with stakes and rope, with timber and stones waiting to be used."""
    pieces = pad(1.95, 1.95, 0.05, "path", 14, 7.0)
    corners = [(1.84, 1.84), (-1.84, 1.84), (-1.84, -1.84), (1.84, -1.84)]
    middles = [(0.62, 1.86), (-1.86, 0.1), (-0.1, -1.86), (1.86, 0.0)]
    for k, (x, y) in enumerate(corners + middles + [(-0.62, 1.86)]):
        tall = 0.92 if k < 4 else 0.70
        pieces.append(limb([(x, y, DEEP * 0.6), (x + 0.02 * (-1) ** k, y, tall)], [0.075, 0.07], "wood_light", 6, 2))
        pieces.append(limb([(x, y, tall - 0.20), (x, y, tall - 0.06)], [0.095, 0.095], "bobber", 6, 2, foot=True))
    line = [(-0.62, 1.86), corners[1], middles[1], corners[2], middles[2], corners[3], middles[3], corners[0], middles[0]]
    for a, b in zip(line, line[1:]):      # the gap at the front is the entrance
        a, b = np.array([*a, 0.56]), np.array([*b, 0.56])
        pieces.append(limb([a, (a + b) / 2 - [0, 0, 0.12], b], [0.032, 0.032, 0.032], "bedroll", 4, 5, tip=False))

    for y in (-1.35, -0.35):
        pieces.append(box((-0.45, y, 0.12), (2.0, 0.16, 0.16), "wood_dark", 0.03))
    stack = [(-1.13 + 0.34 * i, 0.32) for i in range(5)] + [(-0.96 + 0.34 * i, 0.60) for i in range(4)] + [(-0.62, 0.88), (-0.28, 0.88)]
    for k, (x, z) in enumerate(stack):
        middle = (x, -0.85 + 0.09 * np.sin(k * 2.3), z)
        color = ("wood_light", "wood", "wood_light")[k % 3]
        pieces.append(box(middle, (1.75, 0.30, 0.26), color, 0.035, turn(90), end_color="wood_cut"))
    for k, (x, y, s) in enumerate(((1.15, -0.95, 0.62), (0.98, -0.40, 0.50), (1.42, -0.42, 0.44), (1.22, -0.66, 0.44))):
        pieces.append(rock((s, s * 0.85, s * 0.72), 50 + k, cuts=7, bevel=0.035).moved(offset=(x, y, 0.05 if k < 3 else 0.34)))
    # planks on a trestle and a hammer
    for x in (0.55, 1.35):
        for s in (-1, 1):
            pieces.append(beam((x, 0.85 + s * 0.24, 0.0), (x, 0.85, 0.52), 0.09, 0.09, "wood_dark"))
    pieces.append(box((0.95, 0.85, 0.56), (1.45, 0.30, 0.09), "wood_light", 0.03, turn(-4), end_color="wood_cut"))
    pieces += moved(parts.hammer(0.58), turn(-62), (0.95, 0.86, 0.68))
    return pieces


# --- registration --------------------------------------------------------------------------------------------

def within(make, width, depth):
    """Stops the build when a model leaves its footprint. Only the roof may overhang."""
    def checked():
        made = make()
        for pieces in (made.values() if isinstance(made, dict) else [made]):
            for piece in pieces:
                points = np.asarray(piece.vertices if isinstance(piece, Solid) else piece.grid).reshape(-1, 3)
                for limit, some in ((0.0, points[points[:, 2] < HEAD]), (OVERHANG, points)):
                    if len(some) and (np.abs(some[:, :2]) > np.array([width, depth]) / 2 + limit + 1e-3).any():
                        reach, middle = np.abs(some[:, :2]).max(axis=0).round(2), some.mean(axis=0).round(2)
                        raise SystemExit("%s leaves its footprint: a piece around %s reaches %s" % (make.__name__, middle, reach))
        return made
    return checked


# name: (function, triangle budget)
MODELS = {
    "Workshop_L1": (within(workshop_l1, 4, 3), 4000), "Workshop_L2": (within(workshop_l2, 4, 3), 4000),
    "Shelter_L1": (within(shelter_l1, 4, 4), 4000), "Shelter_L2": (within(shelter_l2, 4, 4), 4000),
    "Shelter_L3": (within(shelter_l3, 4, 4), 4000), "BuildingSite": (within(building_site, 4, 4), 4000),
}

if __name__ == "__main__":
    showcase.run(__doc__, MODELS)

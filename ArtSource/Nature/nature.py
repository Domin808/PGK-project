"""Builds trees, stones, plants and small decorations as FBX files for Unity.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Nature/nature.py -- --out Assets/_Project/Art/Nature/Models

Options, also in the other scripts for static models:
    --previews <folder>    renders every model; with --hero <folder with Hero.fbx> next to the settler
    --only Tree_Spring_A,RockDeposit    builds just these
    --palette Assets/_Project/Art/Shared/Palette.png    refreshes the shared texture after adding a colour
Every model is one function in MODELS. To add one, write a function that returns pieces and register it.

Units are metres, zero lies on the ground in the middle, the front faces -Y in Blender and +Z in Unity.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import numpy as np

from lib.geometry import Part, TAU, tilt
from Nature import kit, showcase
from Nature.kit import lathe, leaf, limb, puff, rock

BLADE_ANGLE = 2.399963      # golden angle: spreads branches and blades without visible rows


def around(angle, radius, z=0.0):
    return np.array([np.cos(angle) * radius, np.sin(angle) * radius, z])


# --- early spring trees ----------------------------------------------------------------------------

def roots(count, radius, reach, color="bark", start=0.3):
    pieces = []
    for k in range(count):
        a = start + k * TAU / count + 0.25 * np.sin(k * 2.1)
        pieces.append(limb([around(a, radius * 0.45, 0.34), around(a, radius * 1.05, 0.12), around(a, reach, -0.10)],
                           [radius * 0.42, radius * 0.40, radius * 0.22], color, columns=5, rows=3, tip=False))
    return pieces


def bough(start, angle, reach, rise, thickness, bend=0.0, color="bark"):
    """Branch that leaves the trunk sideways and then turns up."""
    start = np.asarray(start, dtype=float)
    middle = start + around(angle, reach * 0.55, rise * 0.30)
    end = start + around(angle + bend, reach, rise)
    return limb([start, middle, end], [thickness, thickness * 0.80, thickness * 0.48], color, columns=5, rows=4, tip=False), end


def spring_tree(trunk, thickness, boughs, top, seed):
    """trunk: line of points. boughs: (share of the trunk, angle in degrees, reach, rise, thickness, bend).

    Every bough ends with a small cloud of young leaves, so the crown stays airy. top: size of the highest cloud.
    """
    random = np.random.default_rng(seed)
    trunk = np.array(trunk, dtype=float)
    pieces = [limb(trunk, thickness, "bark", columns=7, rows=5)] + roots(4, thickness[1] * 1.15, thickness[1] * 2.3)

    def cloud(center, radii, rows, columns, light="bud"):
        """Uneven ball of leaves, dark below and light on top, which gives the crown depth in any light."""
        leaves = puff(center, radii, "bud", rows, columns, 0.16, len(pieces) + seed)
        leaves.color = ["grass_dark"] + ["grass"] * (rows - 4) + [light] * 2
        pieces.append(leaves)

    def tuft(end, angle, size, is_big):
        cloud(end + around(angle, 0.04, size * 0.30), (size * 1.18, size * 1.18, size * 0.88), 6, 9)
        side = angle + (1.9 if len(pieces) % 2 else -1.9)
        cloud(end + around(side, size * 0.98, -size * 0.12), (size * 0.80, size * 0.80, size * 0.60), 5, 7, "grass")
        if is_big:
            cloud(end + around(side + 2.6, size * 0.92, size * 0.10), (size * 0.58, size * 0.58, size * 0.46), 5, 6)

    for k, (share, angle, reach, rise, width, bend) in enumerate(boughs):
        at = share * (len(trunk) - 1)
        i = min(int(at), len(trunk) - 2)
        start = trunk[i] + (trunk[i + 1] - trunk[i]) * (at - i)
        piece, end = bough(start, np.radians(angle), reach, rise, width, np.radians(bend))
        pieces.append(piece)
        tuft(end, np.radians(angle + bend), 0.33 * random.uniform(0.9, 1.12), k == 0)
    tuft(trunk[-1], 0.8, top, True)
    return pieces


def tree_spring_a():
    """Wide crown of thick bare branches with the first buds on their ends.

    The lowest branch starts 2 m above the ground, so the crown does not cover the person cutting the tree.
    """
    boughs = [(0.50, 20, 1.78, 1.05, 0.135, 14), (0.55, 145, 1.88, 1.15, 0.135, -16), (0.61, 262, 1.50, 1.10, 0.125, 12),
              (0.70, 85, 1.25, 1.15, 0.115, -12), (0.76, 325, 1.20, 1.15, 0.105, 14), (0.82, 205, 1.05, 1.10, 0.10, 10)]
    return spring_tree([(0, 0, -0.10), (0.05, 0.02, 0.9), (-0.08, 0.05, 1.9), (0.04, -0.04, 3.1), (0.10, 0, 4.51)],
                       [0.34, 0.27, 0.23, 0.17, 0.09], boughs, 0.42, 11)


def tree_spring_b():
    """Taller and narrower, with branches that climb steeply out of the last patch of snow."""
    boughs = [(0.44, 62, 1.10, 1.45, 0.13, 10), (0.50, 238, 1.20, 1.50, 0.13, -12), (0.59, 335, 1.05, 1.40, 0.115, 12),
              (0.66, 145, 0.86, 1.40, 0.105, -12), (0.78, 20, 0.64, 1.05, 0.09, 10)]
    return spring_tree([(0, 0, -0.10), (-0.10, 0.03, 1.1), (0.06, -0.04, 2.3), (-0.04, 0.05, 3.6), (0.06, 0, 5.22)],
                       [0.31, 0.24, 0.20, 0.15, 0.08], boughs, 0.38, 47) + [
        puff((0.16, -0.10, -0.01), (0.70, 0.52, 0.075), "melt_snow", 5, 12, lumps=0.20, seed=8, floor=-0.03)]


# --- snowy spruces -----------------------------------------------------------------------------------

def skirt(low, high, radius, lobes, turn, center, color="spruce", snow=0.86, lean=(0, 0), top=0.24, seed=0, closed_top=False):
    """One storey of a spruce: a soft bell with branch tips along the hem and a thick cap of snow on it."""
    random = np.random.default_rng(seed)
    columns = lobes * 3
    place = np.arange(columns) % 3 - 1        # valley between two branches, then the two corners of a branch
    a = turn + (np.arange(columns) // 3 + np.array([-0.5, -0.24, 0.24])[place + 1]) / lobes * TAU
    tip = np.where(place == -1, 0.0, 1.0)
    uneven = 1 + 0.05 * np.repeat(random.uniform(-1.5, 1.5, lobes), 3)
    height = high - low
    direction = np.stack([np.cos(a), np.sin(a), np.zeros(columns)], axis=1)

    def row(share, z, out=0.0):
        """share: distance from the axis, 1 at the hem. Valleys between tips are shorter and higher."""
        reach = radius * share * (1 - 0.20 * (1 - tip) * share ** 2) * (1 + (uneven - 1) * share)
        points = direction * (reach + out)[:, None]
        points[:, 2] = z + 0.10 * height * (1 - tip) * share ** 3
        points[:, :2] += np.outer(points[:, 2] - low, lean)
        return points + center

    def surface(share):
        """Height of the bell at a distance from the axis."""
        return low + 0.13 * height + (high - low - 0.13 * height) * max(1 - share, 0) ** 1.15 / (1 - top) ** 1.15

    middle = 0.56
    hem = [np.broadcast_to(row(0, low + 0.30 * height).mean(axis=0), (columns, 3)), row(0.92, low), row(1.0, low + 0.10 * height)]
    body = Part("skirt", np.array(hem + [row(middle, surface(middle)), row(top, surface(top))]), color=color)

    def lying(shares, lift):
        """Points above the body, following its faces exactly, so green never pokes through the snow."""
        t = ((np.broadcast_to(shares, columns) - middle) / (1 - middle))[:, None]
        points = body.grid[3] * (1 - t) + body.grid[2] * t
        return points + direction * lift * 0.5 + [0, 0, lift]

    wave = snow * (1 + 0.08 * np.repeat(random.uniform(-1.5, 1.5, lobes), 3)) * (0.86 + 0.14 * tip)
    wave = np.clip(wave, middle + 0.02, 0.94)
    thick = 0.05 + 0.04 * radius
    rows = [lying(wave - 0.02, -0.015), lying(wave + 0.015, thick * 0.65), lying(middle * 0.94, thick)]
    rows.append(body.grid[4] + direction * thick * 0.5 + [0, 0, thick * 0.8])
    if closed_top:
        rows.append(np.broadcast_to(rows[-1].mean(axis=0) + [0, 0, 0.16 * height], (columns, 3)))
    # The shaded hem separates the storeys, also where white lies on white.
    return [body, Part("snow", np.array(rows), color=["snow_shade", "snow_shade"] + ["melt_snow"] * (len(rows) - 3))]


def spruce(storeys, trunk_top, seed, drift):
    pieces = [limb([(0, 0, -0.1), (0, 0, trunk_top)], [0.25, 0.20], "bark", columns=7, rows=2, tip=False)]
    for k, (low, high, radius, lobes, center, lean) in enumerate(storeys):
        pieces += skirt(low, high, radius, lobes, k * 1.1 + seed, np.array([*center, 0.0]), lean=lean, seed=seed * 7 + k,
                        closed_top=k == len(storeys) - 1, snow=0.74 if k == len(storeys) - 1 else 0.81)
    a = np.linspace(0, TAU, 12, endpoint=False)
    mound = lambda r, z: np.stack([np.cos(a) * r * (1 + 0.10 * np.sin(2 * a + seed)), np.sin(a) * r * (1 + 0.10 * np.cos(3 * a)),
                                   np.full(12, z)], axis=1)
    pieces.append(Part("drift", np.array([mound(drift, -0.05), mound(drift * 0.72, 0.13), mound(0.2, 0.26)]), color="snow"))
    return pieces


def tree_snow_a():
    """Tall spruce with four storeys."""
    return spruce([(0.62, 2.35, 1.50, 7, (0, 0), (0, 0)), (1.78, 3.50, 1.22, 6, (0.02, 0.02), (0.01, 0)),
                   (2.92, 4.62, 0.94, 5, (0.0, 0.03), (0.02, 0)), (4.00, 5.62, 0.66, 5, (0.03, 0.02), (0.03, 0.0))], 1.2, 1, 0.85)


def tree_snow_b():
    """Shorter and wider spruce, bent under heavier snow."""
    return spruce([(0.50, 2.35, 1.72, 8, (0, 0), (0, 0)), (1.75, 3.55, 1.34, 7, (0.04, -0.03), (0.03, -0.02)),
                   (3.02, 4.95, 0.94, 6, (0.10, -0.06), (0.09, -0.05))], 1.1, 2, 0.95)


# --- what is left after work, stones -----------------------------------------------------------------

def tree_stump():
    ring = lambda k, a: (1 + 0.05 * np.sin(3 * a + 1), np.zeros_like(a) if k < 2 else 0.05 * np.cos(a))
    side = lathe([(0.46, -0.06), (0.35, 0.16), (0.315, 0.42), (0.30, 0.47)], "bark", 12, wave=ring)
    top = lathe([(0.30, 0.47), (0.265, 0.485), (0.17, 0.485)], "wood_cut", 12, wave=lambda k, a: ring(2, a))
    core = lathe([(0.17, 0.485), (0.11, 0.487), (0.0, 0.487)], "wood_light", 12, wave=lambda k, a: ring(2, a))
    return [side, top, core] + roots(5, 0.33, 0.68)


def loose_stones():
    """A handful of rounded stones, light on purpose: they are picked up by hand."""
    stones = [((0.02, -0.05), (0.27, 0.23, 0.19), "stone_light", 3), ((-0.42, 0.14), (0.20, 0.17, 0.14), "stone", 5),
              ((0.36, 0.26), (0.19, 0.22, 0.15), "stone_light", 8), ((0.46, -0.24), (0.14, 0.12, 0.10), "stone", 13),
              ((-0.24, -0.38), (0.17, 0.14, 0.12), "stone_light", 21), ((-0.04, 0.44), (0.13, 0.12, 0.09), "stone", 34)]
    return [puff((x, y, r[2] * 0.72), r, color, rows=7, columns=9, lumps=0.07, seed=seed, axis=(0.15, 0.1, 1))
            for (x, y), r, color, seed in stones]


def rock_shade(light="stone_light", side="stone", dark="stone_dark"):
    return lambda n, c, is_edge: light if (is_edge and n[2] > 0.1) or n[2] > 0.86 else dark if n[2] < -0.25 else side


def rock_deposit():
    """Big angular rock split by a rusty vein, the mark of something worth a pickaxe."""
    split = np.array([0.94, 0.28, 0.20])
    split = split / np.linalg.norm(split)
    middle = np.array([-0.08, 0, 0.8])
    size = (2.0, 1.55, 1.75)
    left = rock(size, 4, bevel=0.07, slices=[(middle - split * 0.10, split)], shade=rock_shade())
    right = rock(size, 4, bevel=0.07, slices=[(middle + split * 0.10, -split)], shade=rock_shade())
    left.moved(offset=(-0.02, 0, 0))
    right.moved(tilt((0, 1, 0), 4), (0.03, 0, -0.10))
    vein = rock((1.86, 1.42, 1.62), 4, color="boot", edge_color="wood", bevel=0.05,
                slices=[(middle - split * 0.16, -split), (middle + split * 0.16, split)])
    side = rock((1.05, 0.95, 0.85), 9, cuts=8, bevel=0.06, shade=rock_shade()).moved(offset=(0.92, -0.42, 0))
    small = rock((0.70, 0.62, 0.52), 15, cuts=8, bevel=0.05, shade=rock_shade()).moved(offset=(-0.78, -0.72, 0))
    nugget = rock((0.42, 0.36, 0.34), 22, cuts=8, bevel=0.04, color="boot", edge_color="wood").moved(offset=(0.28, -0.94, 0))
    return [left, right, vein, side, small, nugget]


def rock_deposit_depleted():
    """The same footprint after mining: a flat broken base and rubble."""
    low = rock_shade("stone", "stone_dark", "stone_dark")
    flat = lambda z, tip=(0, 0, 1): [((0, 0, z), tip)]
    base = rock((2.0, 1.55, 1.2), 4, bevel=0.05, slices=flat(0.24, (0.10, -0.06, 1)), shade=low)
    step = rock((1.05, 0.95, 0.9), 9, cuts=8, bevel=0.05, slices=flat(0.38, (-0.2, 0.1, 1)), shade=low).moved(offset=(-0.45, 0.28, 0))
    chips = [rock((s, s * 0.8, s * 0.7), 30 + k, cuts=7, bevel=0.03, shade=low).moved(offset=(x, y, 0))
             for k, (x, y, s) in enumerate(((0.98, -0.40, 0.42), (-0.86, -0.66, 0.36), (0.34, -0.92, 0.28), (0.30, 0.10, 0.62)))]
    return [base, step] + chips


# --- plants and decorations ----------------------------------------------------------------------------

def grass_tuft():
    """Tall dry grass that can be gathered: thick bent blades and a few golden plumes."""
    random = np.random.default_rng(6)
    pieces = []
    for k in range(16):
        a = k * BLADE_ANGLE
        r = 0.04 + 0.16 * np.sqrt(k / 16)
        reach = 0.16 + 0.46 * (k / 16) + random.uniform(-0.04, 0.04)
        height = 0.84 - 0.46 * (k / 16) + random.uniform(-0.05, 0.05)
        pieces.append(leaf(around(a, r, -0.03), around(a + random.uniform(-0.25, 0.25), r + reach, height), 0.17,
                           ("thatch", "grass_dry", "thatch", "wood_light")[k % 4], droop=0.16 + 0.20 * k / 16))
    for k in range(5):
        a = 0.6 + k * TAU / 5
        foot, top = around(a, 0.05, 0.2), around(a + 0.3, 0.16 + 0.09 * (k % 2), 0.80 - 0.05 * k)
        pieces.append(limb([foot, top], [0.025, 0.025], "wood_light", 3, 2, tip=False))
        pieces.append(puff(top, (0.085, 0.085, 0.19), "thatch" if k % 2 else "wood_light", rows=5, columns=6, axis=top - foot))
    return pieces


def fishing_spot():
    """Rings on the water and the shadows of two fish. Zero is the water level."""
    def ripple(radius, width, height, start, length, columns=20):
        a = np.radians(start) + np.linspace(0, 1, columns) * np.radians(length)
        taper = np.sqrt(np.clip(1 - np.linspace(-1, 1, columns) ** 4, 0, 1))
        rows = [np.stack([np.cos(a) * (radius + s * width / 2 * taper), np.sin(a) * (radius + s * width / 2 * taper),
                          np.full(columns, z)], axis=1) for s, z in ((-1, 0.005), (0, height), (1, 0.005))]
        part = Part("ripple", np.array(rows), closed=False, color="foam")
        part.outside = (0, 0, 1)
        return part

    def fish(center, turn, scale):
        #       nose                                               tail root       tail fin
        x = np.array([-0.56, -0.50, -0.38, -0.20, 0.0, 0.18, 0.32, 0.40, 0.50, 0.62, 0.60])
        half = np.array([0.02, 0.09, 0.15, 0.19, 0.17, 0.11, 0.055, 0.05, 0.12, 0.19, 0.17])
        bend = 0.07 * np.sin((x + 0.1) * 3.4)
        rows = [np.stack([x, bend + side * half, np.full(len(x), z)], axis=1) for side, z in ((-1, 0.01), (0, 0.035), (1, 0.01))]
        part = Part("fish", np.array(rows) * [scale, scale, 1] @ tilt((0, 0, 1), turn).T + np.asarray(center), closed=False,
                    color="water_deep")
        part.outside = (0, 0, 1)
        return part

    return [ripple(1.50, 0.10, 0.035, 25, 125), ripple(1.50, 0.10, 0.035, 200, 135),
            ripple(1.06, 0.11, 0.045, 95, 150), ripple(1.06, 0.11, 0.045, 275, 140),
            ripple(0.20, 0.10, 0.05, 0, 180, 9), ripple(0.20, 0.10, 0.05, 180, 180, 9),
            fish((0.05, -0.62, 0), 8, 0.95), fish((-0.10, 0.60, 0), 196, 0.72)]


def deco_bush():
    """Bare shrub waking up after winter: arched twigs over a mossy mound.

    Its buds are darker than the leaves of trees, because a bush cannot be gathered.
    """
    random = np.random.default_rng(12)
    pieces = [puff((0, 0, 0.02), (0.46, 0.42, 0.26), "grass_dark", rows=6, columns=11, lumps=0.10, seed=61, floor=-0.04)]
    for k in range(10):
        a = k * BLADE_ANGLE
        reach = 0.16 + 0.44 * np.sqrt(k / 10)
        top = 0.88 - 0.62 * (k / 10) + random.uniform(-0.05, 0.05)
        line = [around(a, reach * 0.15, 0.10), around(a, reach * 0.55, top * 0.72), around(a + 0.15, reach, top)]
        pieces.append(limb(line, [0.045, 0.035, 0.022], "bark", 4, 3, tip=False))
        pieces.append(puff(line[2], (0.15, 0.15, 0.11), "grass", rows=4, columns=6, seed=k))
        pieces.append(puff(line[1] + around(a + 1.6, 0.06, 0.03), 0.10, "grass_dark" if k % 2 else "grass", rows=4, columns=5, seed=k + 20))
    return pieces


def deco_flowers():
    """Snowdrops, the first flowers of the year: a clump of leaves with a few small bells, so they stay in the background."""
    random = np.random.default_rng(3)
    pieces = []
    for k in range(7):
        a = k * BLADE_ANGLE
        x, y = around(a, 0.10 + 0.32 * np.sqrt(k / 7))[:2]
        h = random.uniform(0.27, 0.40)
        side = around(a + 0.5, 0.10)
        pieces.append(limb([(x, y, -0.02), (x, y, h * 0.8), np.array([x, y, h]) + side * 0.6], [0.022, 0.018, 0.016], "grass_dark", 4, 3, tip=False))
        bell = np.array([x, y, h - 0.045]) + side
        pieces.append(lathe([(0.0, 0.065), (0.040, 0.04), (0.062, -0.025), (0.040, -0.055), (0.0, -0.04)], "melt_snow", 6, bell))
        for s in (-1, 1):
            tip = np.array([x, y, 0]) + around(a + s * 1.3, 0.22, h * 0.70)
            pieces.append(leaf((x, y, -0.02), tip, 0.11, "grass_dark" if s > 0 else "grass", droop=0.06, rows=4))
    return pieces


def deco_snow_pile():
    def drift(center, radii, rows, columns, seed):
        part = puff(center, radii, "snow", rows, columns, lumps=0.18, seed=seed, floor=-0.05)
        part.color = ["snow_shade"] * (rows // 2) + ["melt_snow"] * (rows - 1 - rows // 2)
        return part

    return [drift((0, 0, 0.0), (0.88, 0.64, 0.30), 9, 14, 2), drift((0.62, 0.24, -0.03), (0.52, 0.42, 0.19), 7, 11, 5),
            drift((-0.54, -0.34, -0.03), (0.50, 0.36, 0.15), 7, 10, 9)]


def deco_ice():
    """Broken plates of ice pushed up from the frozen ground."""
    shade = lambda n, c, is_edge: "snow_shade" if is_edge and n[2] > 0.25 else "ice" if n[2] > 0.15 or n[1] < -0.8 else "ice_deep"
    pieces = []
    for k, (x, y, size, axis, angle) in enumerate(((0.02, 0.05, (0.62, 0.34, 1.10), (1, 0.3, 0), -16),
                                                   (0.42, -0.10, (0.46, 0.30, 0.76), (0.2, 1, 0), 24),
                                                   (-0.40, 0.02, (0.48, 0.30, 0.66), (0, 1, 0.2), -26),
                                                   (0.10, -0.42, (0.40, 0.28, 0.42), (1, 0, 0), 24))):
        pieces.append(rock(size, 70 + k, cuts=6, bevel=0.03, floor=-0.12, shade=shade).moved(tilt(axis, angle), (x, y, 0)))
    pieces.append(puff((0, -0.05, -0.02), (0.78, 0.62, 0.15), "snow", 6, 12, lumps=0.05, seed=4, floor=-0.04))
    return pieces


# name: (function, triangle budget)
MODELS = {
    "Tree_Spring_A": (tree_spring_a, 1200), "Tree_Spring_B": (tree_spring_b, 1200),
    "Tree_Snow_A": (tree_snow_a, 1200), "Tree_Snow_B": (tree_snow_b, 1200),
    "TreeStump": (tree_stump, 800), "LooseStones": (loose_stones, 800),
    "RockDeposit": (rock_deposit, 800), "RockDeposit_Depleted": (rock_deposit_depleted, 800),
    "GrassTuft": (grass_tuft, 800), "FishingSpot": (fishing_spot, 800),
    "Deco_Bush": (deco_bush, 800), "Deco_Flowers": (deco_flowers, 800),
    "Deco_SnowPile": (deco_snow_pile, 800), "Deco_Ice": (deco_ice, 800),
}

if __name__ == "__main__":
    showcase.run(__doc__, MODELS)

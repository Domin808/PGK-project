"""Builds the supply chest and the shipwreck as FBX files for Unity.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Props/props.py -- --out Assets/_Project/Art/Props/Models

Options: --previews <folder> [--hero <folder with Hero.fbx>] renders every model, --only SupplyChest builds just this one.
Units are metres, zero lies on the ground in the middle, the front faces -Y in Blender and +Z in Unity.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import numpy as np

from lib.geometry import TAU, tilt, unit
from Nature import kit, showcase
from Nature.kit import board, lathe, limb, plank, prism, puff

# --- chest -------------------------------------------------------------------------------------------

CHEST = np.array([1.16, 0.74, 0.46])      # outer width, depth and height without the lid
WALL = 0.065
HINGE = (0, CHEST[1] / 2, CHEST[2])       # back edge, where the lid turns around the X axis


def supply_chest():
    """Chest from the ship. The lid is a separate object. Turning it by -105 degrees around X in Unity opens it."""
    width, depth, height = CHEST
    body = []
    half = (height - 0.05) / 2
    for level, color in ((0, "wood"), (1, "wood")):
        z = 0.05 + half * (level + 0.5)
        front = board((width - 0.02, WALL, half), color, 0.016)
        front.colors = [("wood_dark" if n > 0.5 else c) for n, c in zip(facing(front, (0, 1, 0)), front.colors)]
        body.append(front.moved(offset=(0, (WALL - depth) / 2, z)))
        for side in (-1, 1):
            end = board((depth - 0.10, WALL, half), color, 0.016).moved(tilt((0, 0, 1), 90))
            end.colors = [("wood_dark" if n > 0.5 else c) for n, c in zip(facing(end, (-side, 0, 0)), end.colors)]
            body.append(end.moved(offset=(side * (width - WALL) / 2, 0, z)))
    back = board((width - 0.02, WALL, half * 2), "wood", 0.016)
    back.colors = [("wood_dark" if n > 0.5 else c) for n, c in zip(facing(back, (0, -1, 0)), back.colors)]
    body.append(back.moved(offset=(0, (depth - WALL) / 2, 0.05 + half)))
    body.append(prism([(-depth / 2 + 0.03, 0.10), (depth / 2 - 0.03, 0.10), (depth / 2 - 0.03, 0.06), (-depth / 2 + 0.03, 0.06)],
                      width - 0.06, ["wood_dark"] * 5, bevel=0))
    for x in (-0.36, 0.36):
        body.append(board((0.10, 0.035, height), "metal_dark", 0.012).moved(offset=(x, -depth / 2 - 0.008, height / 2)))
    for side in (-1, 1):      # rope handles
        x = side * (width / 2 + 0.01)
        body.append(limb([(x, -0.15, 0.34), (x + side * 0.07, -0.08, 0.22), (x + side * 0.07, 0.08, 0.22), (x, 0.15, 0.34)],
                         [0.028] * 4, "rope", 4, 4, tip=False))

    # The lid is modelled closed: an arch of boards, two round ends and iron bands
    turns = np.linspace(0, np.pi, 8)
    rise = 0.30
    arch = lambda grow: [(-np.cos(t) * (depth / 2 + grow), height + 0.012 + np.sin(t) ** 0.9 * (rise + grow)) for t in turns]
    outer, inner = arch(0.02), arch(-0.05)
    staves = ["wood_light" if k % 2 else "wood" for k in range(7)]
    lid = [prism(outer + inner[::-1], width + 0.03, staves + ["wood"] + ["wood_dark"] * 7 + ["wood", "wood"], 0.012)]
    for side in (-1, 1):
        cap = prism(arch(-0.012), 0.05, ["wood"] * 9, bevel=0, center=side * (width / 2 - 0.045))
        lid.append(cap)
    for x in (-0.36, 0.36):
        lid.append(prism(arch(0.045) + arch(0.0)[::-1], 0.10, ["metal_dark"] * 17, bevel=0, center=x))
    lid.append(board((0.17, 0.05, 0.20), "metal", 0.018).moved(offset=(0, -depth / 2 - 0.035, height + 0.005)))
    return {"SupplyChest": body, "Lid": (lid, HINGE)}


def facing(solid, direction):
    """How much every face looks in the direction, from -1 to 1."""
    result = []
    for face in solid.faces:
        p = solid.vertices[face]
        result.append(float(np.dot(unit(np.cross(p, np.roll(p, -1, axis=0)).sum(axis=0)), direction)))
    return result


# --- shipwreck -----------------------------------------------------------------------------------------

LENGTH, BEAM, STRAKES = 6.4, 1.45, 6


def hull(s, v, lift=0.0):
    """Point of the hull. s: 0 at the break, 1 at the bow. v: 0 at the keel, 1 at the rail, negative on the other side."""
    s, v = np.broadcast_arrays(np.asarray(s, dtype=float), np.asarray(v, dtype=float))
    forward = np.clip(s, 0, 1)
    half = BEAM * np.clip(1 - forward ** 2.6, 0, 1) ** 0.62 + 0.03
    keel = 0.75 * forward ** 5
    rail = 1.75 + 0.85 * forward ** 2
    side = np.sign(v) * np.abs(v) ** 0.55
    rake = 0.75 * forward ** 6 * np.abs(v)
    return np.stack([(s - 0.45) * LENGTH + rake, side * (half - lift), keel + (rail - keel) * np.abs(v) ** 1.7 + lift * 0.4], axis=-1)


def shipwreck_hull():
    """Front half of a small ship thrown on the beach: ribs, torn planks, a broken mast and the rest of a sail."""
    pieces = []
    #        where each plank breaks off, from the keel up
    breaks = {1: (-0.06, 0.02, 0.10, 0.22, 0.13, 0.34), -1: (0.02, -0.04, 0.16, 0.30, 0.42, 0.24)}
    # every board bends at the same places, so neighbours never cut through each other
    bends = 1 - 1.04 * np.linspace(1, 0, 10) ** 1.7
    for side in (1, -1):
        for k in range(STRAKES):
            low, high = k / STRAKES, (k + 1) / STRAKES
            s = np.concatenate([[breaks[side][k]], bends[bends > breaks[side][k] + 0.05]])
            a, b = hull(s, side * max(low, 0.02)), hull(s, side * high)
            middle = hull(s, side * (low + high) / 2)
            out = np.cross(unit(np.gradient(middle, axis=0)), b - a) * side
            middle = middle + unit(out) * 0.025 * (k % 2)      # every second board lies over its neighbours
            wide = np.linalg.norm(b - a, axis=1) * 1.14      # boards overlap, otherwise light leaks through
            color = "shirt" if k == STRAKES - 1 else ("wood", "wood_dark", "wood")[k % 3]
            pieces.append(plank(middle, out, wide, 0.09, color, "wood_cut", tear=(-0.22, 0.26, 0.14)[k % 3]))
    for s, reach in ((-0.17, 0.80), (-0.02, 0.98), (0.14, 1.06), (0.32, 1.06)):      # ribs
        v = np.linspace(-1, 1, 9) * reach
        pieces.append(limb(hull(np.full(9, s), np.where(np.abs(v) < 0.01, 0.0, v), 0.09), [0.10, 0.085, 0.10, 0.085, 0.10],
                           "wood_dark" if s < 0 else "wood", 5, 10, foot=True))
    keel = np.concatenate([hull(np.linspace(-0.30, 0.96, 8), 0.0), hull(np.ones(5), np.array([0.12, 0.35, 0.6, 0.85, 1.12]))])
    keel[:, 1] = 0
    pieces.append(limb(keel, [0.10, 0.13, 0.15, 0.13], "wood_dark", 6, 18, foot=True))
    for side, first in ((1, 0.36), (-1, 0.26)):
        pieces.append(limb(hull(np.linspace(first, 0.995, 6), side * 1.02), [0.085, 0.10, 0.09], "wood_light", 5, 8, foot=True))
    for k, s in enumerate((0.60, 0.68, 0.76, 0.84)):      # what is left of the deck
        edge = hull(s, 0.74, 0.08)
        turn = tilt((0, 0, 1), (4, -2, 3, -3)[k])
        pieces.append(board((edge[1] * 2 * (0.94, 1, 0.9, 1)[k], 0.44, 0.07), ("wood_light", "wood", "wood_light", "wood")[k], 0.02,
                            end_color="wood_cut").moved(turn @ tilt((0, 0, 1), 90), (edge[0], 0, edge[2] + 0.05)))

    foot, top = hull(0.44, 0.0) + [0, 0, 0.05], hull(0.44, 0.0) + [0.50, 0.12, 3.30]
    pieces.append(limb([foot, (foot + top) / 2 + [0.05, 0, 0], top], [0.15, 0.135, 0.12], "wood", 8, 5, tip=False))
    pieces.append(lathe([(0.12, 0), (0.07, 0.12), (0.0, 0.42)], "wood_cut", 5, top, axis=top - foot + [0.9, 0.3, 0]))
    cross = foot + (top - foot) * 0.84
    pieces.append(limb([cross + [0.13, -1.25, -0.32], cross + [0.13, 0, 0.02], cross + [0.13, 0.95, 0.20]], [0.06, 0.08, 0.055], "wood_dark", 6, 4, foot=True))
    pieces += sail(cross)

    # everything leans on its side and sits in the sand
    turn = tilt((0, 1, 0), -3) @ tilt((1, 0, 0), 13)
    for piece in pieces:
        piece.moved(turn, (0, 0, -0.42))
    pieces.append(puff((0.4, -1.35, -0.05), (2.5, 0.90, 0.26), "sand", 6, 14, lumps=0.07, seed=5, floor=-0.10))
    pieces.append(puff((2.9, 0.15, -0.05), (1.35, 1.05, 0.32), "sand", 6, 12, lumps=0.07, seed=7, floor=-0.10))
    pieces.append(puff((-1.7, 0.9, -0.05), (1.4, 0.9, 0.20), "sand", 6, 11, lumps=0.07, seed=6, floor=-0.10))
    front = tilt((0, 0, 1), -90)      # the bow points forward
    return [piece.moved(front) for piece in pieces]


def sail(cross):
    """Torn cloth hanging from the yard, visible from both sides."""
    columns, rows = 6, 5
    y = np.linspace(-1.18, 0.86, columns)
    length = np.array([1.75, 2.15, 1.45, 1.90, 1.05, 0.55])
    grid = []
    for r in np.linspace(0, 1, rows):
        x = 0.20 + 0.26 * np.sin(r * np.pi * 0.8) * (1 - 0.3 * np.cos(y * 2)) + 0.05 * np.sin(y * 9) * r
        z = np.interp(y, [-1.25, 0, 0.95], [-0.32, 0.02, 0.20]) - r * length
        grid.append(np.stack([x, y, z], axis=1))
    grid = np.array(grid) + cross + [-0.05, 0, 0]
    result = []
    for sign in (1, -1):
        part = kit.Part("sail", grid + [0.012 * sign, 0, 0], closed=False, color="melt_snow")
        part.outside = (sign, 0, 0)
        result.append(part)
    return result


def shipwreck_debris():
    """Cargo and boards washed ashore."""
    pieces = [
        board((2.3, 0.30, 0.08), "wood", 0.02, "wood_cut").moved(tilt((0, 0, 1), 28) @ tilt((0, 1, 0), 3), (-0.50, -0.62, 0.05)),
        board((1.7, 0.27, 0.08), "wood_dark", 0.02, "wood_cut").moved(tilt((0, 0, 1), -34) @ tilt((0, 1, 0), -9), (-0.35, 0.10, 0.16)),
        board((1.2, 0.26, 0.08), "shirt", 0.02, "wood_cut").moved(tilt((0, 0, 1), 74) @ tilt((1, 0, 0), 7), (0.62, -0.85, 0.05)),
    ]
    barrel = [(0.0, 0.05), (0.26, 0.05), (0.275, 0.0), (0.33, 0.20), (0.355, 0.42), (0.33, 0.64), (0.275, 0.84), (0.25, 0.80), (0.0, 0.80)]
    lie = tilt((0, 0, 1), -20) @ tilt((0, 1, 0), 82)
    at = np.array([0.35, 0.62, 0.26])
    pieces.append(lathe(barrel, "wood", 12).moved(lie, at))
    for z, r in ((0.13, 0.318), (0.71, 0.318)):
        pieces.append(lathe([(r - 0.03, z - 0.05), (r + 0.012, z - 0.04), (r + 0.012, z + 0.04), (r - 0.03, z + 0.05)], "metal_dark", 12).moved(lie, at))
    a = np.linspace(0, 2 * TAU, 18)
    coil = np.stack([0.95 + np.cos(a) * (0.27 - 0.02 * a / TAU), -0.05 + np.sin(a) * (0.27 - 0.02 * a / TAU), 0.05 + 0.055 * a / TAU], axis=1)
    pieces.append(limb(coil, [0.05, 0.05], "rope", 4, 22, foot=True))
    pieces.append(puff((-0.05, 0.75, -0.06), (1.05, 0.45, 0.20), "sand", 5, 11, lumps=0.06, seed=3, floor=-0.08))
    return pieces


# name: (function, triangle budget)
MODELS = {
    "SupplyChest": (supply_chest, 800), "Shipwreck_Hull": (shipwreck_hull, 3000), "Shipwreck_Debris": (shipwreck_debris, 800),
}

if __name__ == "__main__":
    showcase.run(__doc__, MODELS)

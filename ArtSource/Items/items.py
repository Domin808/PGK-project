"""Builds the tools the settler holds in his hand as FBX files for Unity.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Items/items.py -- --out Assets/_Project/Art/Items/Models

Options: --previews <folder> renders every tool, --only Tool_Axe,Tool_Hammer builds just these.

Units are metres. Zero is the middle of the right hand, the shaft runs along Z and the blade faces -Y
(in Unity: Y and +Z), so a tool put into Socket_HandR of the hero needs no further placing. The left hand
holds the shaft 18 cm lower, therefore between -0.25 and 0.06 the shaft is straight and 4-5 cm thick.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import bpy
import numpy as np

from lib import check, export, geometry as geo, scene, textures
from lib.geometry import Part, TAU, unit
from Nature import kit, showcase
from Nature.kit import Solid, board, lathe, limb


def at(forward, up, side=0.0):
    """Point of a tool. forward: from the shaft towards the blade, up: along the shaft from the right hand."""
    return np.array([side, -forward, up])


# --- shared shapes -------------------------------------------------------------------------------------

FLAT = 0.88      # a shaft is a little narrower from side to side


def shaft(bend, color, columns=7, rows=9, tip=False):
    """Wooden shaft through the points [(up, forward, radius), ...], listed from the bottom."""
    return limb([at(f, z) for z, f, _ in bend], [r for _, _, r in bend], color, columns, rows, flat=FLAT, foot=True, tip=tip)


def sleeve(bend, heights, extra, color, columns=7, slant=0.0):
    """Skin around the shaft at the given heights, that much thicker than the wood. Its corners match the shaft."""
    heights, extra = np.asarray(heights, dtype=float), np.asarray(extra, dtype=float)
    forward, radius = geo.curve(np.asarray(bend, dtype=float), heights).T
    grid = geo.loft([at(f, z) for z, f in zip(heights, forward)], (0, 1, 0), (1, 0, 0), radius + extra, radius * FLAT + extra, columns)
    grid[1:-1, :, 2] += slant * np.cos(np.arange(columns) / columns * TAU)
    return Part("sleeve", grid, color=color)


def cord(bend, low, high, turns, color, extra=0.008, columns=7):
    """Cord wound tightly around the shaft: a row of soft, slightly slanting rolls."""
    z = np.linspace(low, high, turns * 2 + 1)
    swell = np.where(np.arange(len(z)) % 2 == 1, extra * 1.7, extra * 0.8)
    swell[[0, -1]] = -0.004      # both ends sink into the wood
    return sleeve(bend, z, swell, color, columns, slant=0.006)


def band(bend, up, height, color, extra=0.008, columns=7):
    """Metal ring around the shaft."""
    h = height / 2
    return sleeve(bend, (up - h, up - h * 0.8, up + h * 0.8, up + h), (-0.004, extra, extra, -0.004), color, columns)


def spiral(bend, low, high, turns, width, color, thickness=0.009, columns=7):
    """Strip of cloth going around the shaft, with the wood showing between the turns. Its folds match the shaft."""
    z = np.linspace(low, high, round(turns * columns) + 1)
    forward, radius = geo.curve(np.asarray(bend, dtype=float), z).T
    a = TAU / 4 + np.arange(len(z)) / columns * TAU
    out = np.stack([np.cos(a), np.sin(a), np.zeros(len(z))], axis=1)
    line = np.array([at(f, h) for f, h in zip(forward, z)]) + out * radius[:, None] * [FLAT, 1, 1]
    grid = geo.ribbon(line, out, width / 2, thickness, lift=thickness * 0.2)
    grid[:, [0, 3]] -= (out * radius[:, None] * 0.35)[:, None]      # the edges go deep into the wood
    grid[[0, -1]] = grid[[0, -1]].mean(axis=1, keepdims=True)      # both ends close in a point
    return Part("spiral", grid, color=color)


def blade(rows, color, edge_color, steps=(0, 0.10, 0.5, 0.90, 1), nick=None):
    """Axe head. rows, from the back to the cutting edge:
    (forward at the bottom, in the middle and at the top, height of the bottom, height of the top, half thickness).

    The last band gets edge_color. nick: (number of the step, depth) of a chip in the cutting edge.
    """
    q = np.asarray(steps, dtype=float)
    sheet = []
    for low, middle, high, bottom, top, half in rows:
        f = low * (2 * q - 1) * (q - 1) + middle * 4 * q * (1 - q) + high * q * (2 * q - 1)
        rim = np.where((q == 0) | (q == 1), 0.5, 1.0)
        sheet.append(np.stack([half * rim, -f, bottom + (top - bottom) * q], axis=1))
    if nick:
        sheet[-1][nick[0], 1] += nick[1]
    right = np.array(sheet)
    vertices = np.concatenate([right.reshape(-1, 3), right.reshape(-1, 3) * [-1, 1, 1]])
    r_count, c_count = right.shape[:2]
    other = r_count * c_count
    index = lambda r, c: r * c_count + c
    faces, colors = [], []

    def add(corners, name):
        faces.append(corners)
        colors.append(name)

    for r in range(r_count - 1):
        name = edge_color if r == r_count - 2 else color
        for c in range(c_count - 1):
            quad = [index(r, c), index(r, c + 1), index(r + 1, c + 1), index(r + 1, c)]
            add(quad, name)
            add([i + other for i in quad[::-1]], name)
        for c in (0, c_count - 1):
            quad = [index(r, c), index(r + 1, c), index(r + 1, c) + other, index(r, c) + other]
            add(quad if c == 0 else quad[::-1], name)
    for r in (0, r_count - 1):
        for c in range(c_count - 1):
            quad = [index(r, c), index(r, c) + other, index(r, c + 1) + other, index(r, c + 1)]
            add(quad if r == 0 else quad[::-1], color if r == 0 else edge_color)
    return Solid(vertices, faces, colors).facing_out()


def cap(bend, color, columns=7):
    """Lighter end of the wood that sticks out above the head."""
    top, forward, radius = bend[-1]
    grid = geo.loft([at(forward, top + z) for z in (-0.050, -0.040, 0.0, 0.014)], (0, 1, 0), (1, 0, 0), *(
        np.array([0.90, 1.14, 1.12, 0.80]) * radius * k for k in (1, FLAT)), columns)
    return Part("cap", np.concatenate([grid, np.broadcast_to(at(forward, top + 0.020), (1, columns, 3))]), color=color)


# --- axes ----------------------------------------------------------------------------------------------

AXE = [(-0.42, -0.050, 0.036), (-0.34, -0.026, 0.031), (-0.20, -0.004, 0.026), (0.0, 0.002, 0.025), (0.22, 0.022, 0.026),
       (0.42, 0.020, 0.029), (0.56, 0.004, 0.033), (0.655, -0.010, 0.031)]


AXE_HEAD = [(-0.066, -0.070, -0.066, 0.500, 0.612, 0.030), (-0.052, -0.056, -0.052, 0.488, 0.624, 0.043),
            (0.052, 0.052, 0.052, 0.478, 0.628, 0.043), (0.120, 0.124, 0.124, 0.435, 0.640, 0.027),
            (0.172, 0.200, 0.196, 0.352, 0.668, 0.015), (0.206, 0.262, 0.240, 0.312, 0.690, 0.003)]


def axe(bend=AXE, head=AXE_HEAD):
    """Felling axe from the character card: bent wooden shaft, grey head, chip in the cutting edge."""
    chip = 0.18 * (head[-1][1] - head[0][1])
    return [shaft(bend, "wood", rows=13), cap(bend, "wood_light"),
            blade(head, "stone_light", "metal", (0, 0.09, 0.24, 0.33, 0.42, 0.66, 0.91, 1), nick=(3, chip))]


STURDY_AXE = [(-0.43, -0.022, 0.037), (-0.36, -0.012, 0.030), (-0.20, 0.0, 0.026), (0.0, 0.0, 0.025), (0.24, 0.004, 0.027),
              (0.45, 0.002, 0.031), (0.70, -0.002, 0.033)]


STURDY_AXE_HEAD = [
    (-0.128, -0.132, -0.128, 0.505, 0.627, 0.036), (-0.112, -0.116, -0.112, 0.491, 0.641, 0.050),
    (-0.060, -0.060, -0.060, 0.503, 0.631, 0.046), (0.056, 0.056, 0.056, 0.490, 0.644, 0.046),
    (0.108, 0.122, 0.108, 0.452, 0.678, 0.030), (0.150, 0.222, 0.158, 0.350, 0.752, 0.016),
    (0.176, 0.312, 0.188, 0.296, 0.798, 0.003)]


def sturdy_axe(bend=STURDY_AXE, head=STURDY_AXE_HEAD, cloth=(0.075, 0.455, 3, 0.062), layer=0.009,
               collar=0.462, pommel=-0.385):
    """Broad axe: long crescent blade, heavy square back, iron collar, dark shaft wrapped in a strip of cloth."""
    return [shaft(bend, "wood_dark", rows=8), cap(bend, "wood_light"),
            blade(head, "metal_dark", "metal", (0, 0.07, 0.27, 0.5, 0.73, 0.93, 1)),
            band(bend, collar, 0.050, "metal_dark", 0.010), spiral(bend, *cloth, "bedroll", layer),
            band(bend, pommel, 0.050, "metal_dark", 0.007)]


# --- pickaxe and hammer --------------------------------------------------------------------------------

PICKAXE = [(-0.42, -0.012, 0.035), (-0.34, -0.006, 0.029), (-0.18, 0.0, 0.026), (0.0, 0.0, 0.025), (0.28, 0.0, 0.028), (0.645, 0.0, 0.034)]


def pickaxe(bend=PICKAXE, reach=0.30, middle=0.560, thick=1.0, lashing=(0.425, 0.522)):
    """Pick with two long points, tied to the shaft with cord. reach: length of the front point."""
    arc = [at(f * reach, middle - 0.42 * f * f * reach) for f in (-0.92, -0.70, -0.36, 0.0, 0.38, 0.75, 1.0)]
    radii = np.array([0.010, 0.025, 0.038, 0.046, 0.038, 0.025, 0.008]) * thick
    line, width = geo.path(arc, 13), geo.curve(np.stack([np.linspace(0, 1, 7), radii], axis=1), np.linspace(0, 1, 13))
    grid = geo.tube(line, (1, 0, 0), width, width, 6, exponent=2.6, start=TAU / 12)
    ends = [np.broadcast_to(line[k] + unit(line[k] - line[n]) * 0.012 * thick, (1, 6, 3)) for k, n in ((0, 1), (-1, -2))]
    grid = np.concatenate([ends[0], grid, ends[1]])
    return [shaft(bend, "wood"), cap(bend, "wood_light"), Part("point", grid[:4], color="metal"),
            Part("bar", grid[3:12], color="stone_light"), Part("point", grid[11:], color="metal"),
            cord(bend, *lashing, 3, "canvas", 0.010)]


HAMMER = [(-0.17, 0.0, 0.031), (-0.10, 0.0, 0.026), (0.0, 0.0, 0.025), (0.16, 0.0, 0.025), (0.385, 0.0, 0.028)]


def hammer():
    """Short building hammer with a square iron head."""
    turn = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]], dtype=float)      # the length of a board becomes the direction of the blade
    head = [board((0.20, 0.088, 0.100), "metal_dark", 0.014).moved(turn, at(0.0, 0.325)),
            board((0.066, 0.112, 0.124), "metal", 0.016).moved(turn, at(0.112, 0.325)),
            board((0.050, 0.104, 0.114), "metal", 0.016).moved(turn, at(-0.104, 0.325))]
    return [shaft(HAMMER, "wood_light", rows=6), cap(HAMMER, "wood_cut"), *head,
            band(HAMMER, -0.125, 0.045, "strap", 0.006)]


# --- fishing rods --------------------------------------------------------------------------------------

LINE = "fur"
HANG = unit(at(0.93, -0.37))      # straight down while the settler waits for a fish with the rod lifted by 22 degrees


def reel(up, forward, radius, width, color, hub, sides=9):
    """Round reel under the rod, with a foot and a crank on the right side."""
    x, middle = width / 2, at(forward, up)
    turn = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]], dtype=float)
    arm = unit(at(0.6, 0.8))
    start = middle - [x + 0.016, 0, 0]
    knob = lathe([(0.0, -0.006), (0.017, 0.0), (0.017, 0.020), (0.0, 0.026)], hub, 5, start + arm * radius * 0.95, axis=(-1, 0, 0))
    discs = [lathe([(radius * 0.62, 0), (radius * 0.58, 0.008), (0.0, 0.010)], hub, sides * 2 // 3, middle + [side * x, 0, 0], axis=(side, 0, 0)) for side in (-1, 1)]
    return [lathe([(0.0, -x), (radius * 0.86, -x), (radius, -x * 0.6), (radius, x * 0.6), (radius * 0.86, x), (0.0, x)], color, sides, middle, axis=(1, 0, 0)),
            *discs, board((forward, 0.024, 0.032), hub, 0).moved(turn, at(forward / 2, up)),
            limb([start, start + arm * radius * 0.95], [0.009, 0.009], color, 4, 2), knob]


def guide(bend, up, drop, color):
    """Ring that keeps the line close to the rod. Returns the piece and the place where the line goes through."""
    forward, radius = geo.curve(np.asarray(bend, dtype=float), up)[0]
    a = np.linspace(0.12, 0.88, 5) * np.pi
    center = forward + radius * 0.5
    return (limb([at(center + np.sin(t) * drop, up, np.cos(t) * drop * 0.62) for t in a], [0.0075] * 5, color, 3, 5, tip=False),
            at(center + drop * 0.82, up))


def tackle(tip, length, bobber=0.043, hang=HANG, line=0.0075, hook=1.0, sides=3):
    """Line hanging from the end of the rod with the red and white bobber and the hook.

    line: its radius. sides: of the line and the hook, more make the hook rounder.
    """
    end = tip + hang * length
    low = end + hang * bobber * 2.3
    barb = low + hang * 0.055 * hook
    away = unit(np.cross(hang, (1, 0, 0)))
    r = 0.030 * hook
    bend = [barb + hang * r * (1.5 + np.sin(t)) + away * r * (1 - np.cos(t)) for t in np.linspace(0, np.pi, 5)]
    return [
        limb([tip, (tip + end) / 2, end], [line] * 3, LINE, sides, 2, tip=False),
        lathe([(0.013, -0.018), (0.014, 0.004), (bobber * 0.80, bobber * 0.42), (bobber, bobber)], "bobber", sides * 2 + 1, end, axis=hang),
        lathe([(bobber, bobber), (bobber * 0.80, bobber * 1.62), (0.012, bobber * 2.05), (0.0, bobber * 2.3)], "snow", sides * 2 + 1, end, axis=hang),
        limb([low - hang * 0.01, barb], [line * 0.9] * 2, LINE, sides, 2, tip=False),
        limb([barb, *bend, bend[-1] - hang * 0.022 * hook], [0.0095 * hook] * 7, "metal", sides, sides * 2, foot=True),
    ]


OLD_ROD = [(-0.31, 0.0, 0.033), (-0.18, 0.0, 0.027), (0.0, 0.0, 0.025), (0.30, -0.018, 0.022), (0.55, -0.014, 0.020), (0.76, 0.030, 0.018),
           (0.90, 0.105, 0.016)]


def old_rod():
    """Bent wooden rod from the character card."""
    ring, through = guide(OLD_ROD, 0.52, 0.040, "metal_dark")
    tip = at(OLD_ROD[-1][1] + 0.012, OLD_ROD[-1][0] + 0.004)
    start = at(0.118, 0.195)
    slack = [start, (start + through) / 2 + at(0.030, 0), through, (through + tip) / 2 + at(0.034, -0.03), tip]
    return [shaft(OLD_ROD, "wood", 6, 13, tip=True), cord(OLD_ROD, 0.225, 0.295, 2, "bedroll", 0.007, 6),
            *reel(0.15, 0.082, 0.056, 0.046, "metal", "metal_dark"), ring,
            limb(slack, [0.0075] * 5, LINE, 3, 15, tip=False), *tackle(tip, 0.42)]


STURDY_ROD = [(-0.35, 0.0, 0.038), (-0.18, 0.0, 0.028), (0.0, 0.0, 0.026), (0.30, 0.0, 0.029), (0.70, 0.0, 0.025), (1.02, 0.004, 0.021),
              (1.17, 0.020, 0.018)]


def sturdy_rod():
    """Longer, straight rod of dark wood with iron rings at the joints and a big reel."""
    first, a = guide(STURDY_ROD, 0.56, 0.046, "metal")
    second, b = guide(STURDY_ROD, 0.90, 0.042, "metal")
    tip = at(STURDY_ROD[-1][1] + 0.014, STURDY_ROD[-1][0] + 0.004)
    start = at(0.150, 0.215)
    return [shaft(STURDY_ROD, "wood_dark", 6, 7, tip=True), cord(STURDY_ROD, 0.265, 0.385, 3, "bedroll", 0.007, 6),
            *[band(STURDY_ROD, up, 0.050, "metal", 0.009, 6) for up in (0.56, 0.90)],
            *reel(0.165, 0.100, 0.074, 0.058, "metal", "metal_dark"), first, second,
            limb([start, a, b, tip], [0.0075] * 4, LINE, 3, 6, tip=False), *tackle(tip, 0.52, 0.046)]


# --- building all of them --------------------------------------------------------------------------------

BUDGET = 600      # triangles, see docs/STYLE.md
TOOLS = {"Tool_Axe": axe, "Tool_SturdyAxe": sturdy_axe, "Tool_Pickaxe": pickaxe, "Tool_Hammer": hammer,
         "Tool_OldRod": old_rod, "Tool_SturdyRod": sturdy_rod}


def main():
    options = export.arguments(__doc__, only=("", "comma separated names; every tool when empty"))
    scene.reset()
    picture = os.path.join(bpy.app.tempdir, "Palette.png")
    textures.save_palette(picture)
    material = scene.textured_material(kit.MATERIAL, picture)
    heavy, built = [], {}
    for name in [n for n in options.only.split(",") if n] or TOOLS:
        obj = kit.model(name, TOOLS[name](), material)
        (width, depth, height, _), triangles = kit.size([obj])
        # a tool turns with the hand, so it is checked from every side
        holes = check.back_faces([obj], views=60, grid=72, lowest=-0.98) * 100
        print("%-16s %4d / %d triangles   %.2f x %.2f x %.2f m   holes %.2f%%" % (name, triangles, BUDGET, width, depth, height, holes))
        if triangles > BUDGET:
            heavy.append(name)
        kit.export_static(os.path.join(options.out, name + ".fbx"), [obj])
        built[name] = obj
    if options.previews:
        showcase.light()
        for name, obj in built.items():
            for other in built.values():
                other.hide_render = other is not obj
            low, high = (f(v.co.z for v in obj.data.vertices) for f in (min, max))
            camera = scene.card_camera(75, (low + high) / 2, max((high - low) * 1.08, 0.75), 12)
            scene.render(os.path.join(options.previews, name + ".png"), 700, 700)
            bpy.data.objects.remove(camera)
    if heavy:
        raise SystemExit("Over the triangle budget: " + ", ".join(heavy))


if __name__ == "__main__":
    main()

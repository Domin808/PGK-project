"""Walls, roofs, logs and tools that the buildings are put together from.

Everything returns a piece or a list of pieces for Nature/kit.py. Blender axes: Z is up.
"""
import numpy as np

from lib.geometry import Part, TAU, tilt, unit
from Nature.kit import Solid, basis, board, limb, prism

DEEP = -1.0      # foundations reach this low, because the ground under a building may differ by up to 1 m

# Rotations that take a flat drawing (X to the right, Y up, Z towards the viewer) onto a wall seen from outside
FRONT = np.stack([(-1, 0, 0), (0, 0, 1), (0, 1, 0)], axis=1).astype(float)      # faces +Y
BACK = np.stack([(1, 0, 0), (0, 0, 1), (0, -1, 0)], axis=1).astype(float)       # faces -Y
LEFT = np.stack([(0, 1, 0), (0, 0, 1), (1, 0, 0)], axis=1).astype(float)        # faces +X
RIGHT = np.stack([(0, -1, 0), (0, 0, 1), (-1, 0, 0)], axis=1).astype(float)     # faces -X


def moved(pieces, matrix=None, offset=(0, 0, 0)):
    return [piece.moved(matrix, offset) for piece in pieces]


def turn(degrees):
    return tilt((0, 0, 1), degrees)


def box(center, size, color, bevel=0.025, matrix=None, **options):
    """Board placed by its middle. size: along X, Y and Z before the optional rotation."""
    return board(size, color, bevel, **options).moved(matrix, center)


def beam(start, end, width, height, color, end_color=None, bevel=0.025):
    """Square timber between two points."""
    start, end = np.asarray(start, dtype=float), np.asarray(end, dtype=float)
    along = unit(end - start)
    side = unit(np.cross((0, 0, 1) if abs(along[2]) < 0.95 else (0, 1, 0), along))
    matrix = np.stack([along, side, np.cross(along, side)], axis=1)
    return board((np.linalg.norm(end - start), width, height), color, bevel, end_color=end_color).moved(matrix, (start + end) / 2)


OPEN, PLAIN, ROUND = 0, 1, 2      # ends of a log: buried in a wall, seen only from the back, seen by the camera


def log(start, end, radius, color="wood", cut="wood_cut", columns=7, ends=(ROUND, ROUND)):
    """Round timber with light cut ends."""
    start, end = np.asarray(start, dtype=float), np.asarray(end, dtype=float)
    along = unit(end - start)
    frame = basis(along)
    a = np.arange(columns) / columns * TAU + 0.2
    circle = np.outer(np.cos(a), frame[:, 0]) + np.outer(np.sin(a), frame[:, 1])
    rim = radius * 0.2
    soft = [kind == ROUND for kind in ends]
    rows = [start + circle * radius * 0.84] if soft[0] else []
    rows += [start + along * rim * soft[0] + circle * radius, end - along * rim * soft[1] + circle * radius]
    rows += [end + circle * radius * 0.84] if soft[1] else []
    pieces = [Part("log", np.array(rows), color=color)]
    for kind, point, way in ((ends[0], start, -along), (ends[1], end, along)):
        if kind:
            edge = point + circle * radius * (0.84 if kind == ROUND else 1)
            cap = Part("cut", np.array([np.broadcast_to(point + way * radius * 0.05, (columns, 3)), edge]), color=cut)
            cap.outside = way
            pieces.append(cap)
    return pieces


# --- flat pieces that show only their front ----------------------------------------------------------

def lantern(x, y, z):
    """Small lamp on a wall. Returns the metal parts and, separately, the glowing glass."""
    return ([box((x, y, z + 0.17), (0.22, 0.22, 0.07), "metal_dark", 0), box((x, y, z - 0.13), (0.18, 0.18, 0.05), "metal_dark", 0),
             box((x, y - 0.10, z + 0.23), (0.05, 0.26, 0.05), "metal_dark", 0)],
            [box((x, y, z + 0.01), (0.15, 0.15, 0.25), "wood_cut", 0)])


def tile(low, high, depth, color, inset=0.03, wobble=0.0, random=None):
    """Raised block on a wall in the XY plane, without its hidden back."""
    (x0, y0), (x1, y1) = low, high
    corners = np.array([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], dtype=float)
    inner = np.array([(x0 + inset, y0 + inset), (x1 - inset, y0 + inset), (x1 - inset, y1 - inset), (x0 + inset, y1 - inset)])
    if wobble:
        inner = inner + random.uniform(-wobble, wobble, (4, 2))
    vertices = np.concatenate([np.column_stack([corners, np.zeros(4)]), np.column_stack([inner, np.full(4, depth)])])
    faces = [[4, 5, 6, 7]] + [[k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k] for k in range(4)]
    return Solid(vertices, faces, [color] * 5)


def masonry(width, height, seed, colors=("stone_light", "stone", "stone_light", "stone"), courses=6, stone=0.62,
            openings=(), top=None, depth=0.05):
    """Courses of uneven stones on a wall, X from 0 to width and Y from 0 to height.

    openings: (x0, y0, x1, y1) left empty. top: optional function giving the free (x0, x1) at a height, for gables.
    """
    random = np.random.default_rng(seed)
    levels = np.linspace(0, height, courses + 1)
    levels[1:-1] += random.uniform(-0.04, 0.04, courses - 1)
    stones = []
    for low, high in zip(levels, levels[1:]):
        free = [top(high) if top else (0.0, width)]
        for x0, y0, x1, y1 in openings:
            if low < y1 - 0.06 and high > y0 + 0.06:
                free = [part for a, b in free for part in ((a, min(b, x0)), (max(a, x1), b))]
        for a, b in free:
            if b - a < 0.14:
                continue
            count = max(1, round((b - a) / stone))
            cuts = np.linspace(a, b, count + 1)
            cuts[1:-1] += random.uniform(-0.28, 0.28, count - 1) * (b - a) / count
            for x0, x1 in zip(cuts, cuts[1:]):
                stones.append(tile((x0 + 0.012, low + 0.012), (x1 - 0.012, high - 0.012), depth + random.uniform(-0.012, 0.02),
                                   colors[random.integers(len(colors))], 0.035, 0.012, random))
    return stones


def shingles(corner, along, up, length, rise, rows, width, colors, seed, thick=0.08, ragged=0.03):
    """One slope of a roof: rows of thick tiles, each row lying on the one below it.

    corner: lower end of the slope. along, up: directions of the eave and of the slope, whose cross product
    points out of the roof. rise: length of the slope.
    """
    random = np.random.default_rng(seed)
    along, up = unit(along), unit(up)
    out = np.cross(along, up)
    step = rise / rows
    result = []
    for r in range(rows):
        count = max(2, round(length / width))
        cuts = np.linspace(0, length, count + 1)
        cuts[1:-1] += (0.25 if r % 2 else -0.25) * length / count + random.uniform(-0.1, 0.1, count - 1) * length / count
        for a, b in zip(cuts, cuts[1:]):
            low = r * step - (random.uniform(0, ragged) if r else 0.0)
            high, t, bevel, gap = (r + 1) * step + 0.03, thick * random.uniform(0.85, 1.15), 0.025, 0.008
            profile = [(low, -0.01), (low, t - bevel), (low + bevel, t), (min(high, rise), 0.012)]
            points = [corner + along * x + up * v + out * n for x in (a + gap, b - gap) for v, n in profile]
            faces = [[i, i + 4, i + 5, i + 1] for i in range(3)] + [[0, 1, 2, 3], [7, 6, 5, 4]]
            result.append(Solid(points, faces, [colors[random.integers(len(colors))]] * 5))
    return result


def gable_roof(half, eave, ridge, start, end, rows, width, colors, seed, trim, under="wood_dark", thick=0.09, back=1.0,
               gables=(True, True)):
    """Roof with its ridge along X, from start to end. half: distance from the ridge to the lower edge.

    trim: colour of the ridge and of the boards that outline both gables.
    back: how much wider the tiles are on the -Y slope, which the camera sees at a sharp angle or not at all.
    gables: whether the boards are needed at the start and at the end.
    """
    slope = np.array([0, -half, ridge - eave])
    rise = np.linalg.norm(slope)
    up = {side: np.array([0, -side * half, ridge - eave]) / rise for side in (-1, 1)}
    t = 0.10
    outline = [(-half, eave), (0, ridge), (half, eave), (half, eave - t), (0, ridge - t * 1.35), (-half, eave - t)]
    pieces = [prism(outline, end - start, [under] * 7, 0, (start + end) / 2)]
    for side in (1, -1):
        first, along = (end, (-1, 0, 0)) if side == 1 else (start, (1, 0, 0))
        pieces += shingles(np.array([first, side * half, eave]), along, up[side], end - start, rise, rows,
                           width * (1 if side == 1 else back), colors, seed + side, thick)
        for x in np.array([start - 0.02, end + 0.02])[list(gables)]:
            low, high = np.array([x, side * (half + 0.03), eave - 0.09]), np.array([x, 0, ridge + 0.05])
            pieces.append(beam(low, high, 0.09, 0.20, trim))
    pieces.append(box(((start + end) / 2, 0, ridge + 0.05), (end - start + 0.12, 0.22, 0.13), trim, 0.035))
    return pieces


def pad(half_x, half_y, top, color, seed, corner=5.0, columns=28, edge=None):
    """Trodden ground or a plinth under a building. It hides the slope of the terrain down to DEEP."""
    random = np.random.default_rng(seed)
    a = np.arange(columns) / columns * TAU
    c, s = np.cos(a), np.sin(a)
    out = np.stack([np.sign(c) * np.abs(c) ** (2 / corner) * half_x, np.sign(s) * np.abs(s) ** (2 / corner) * half_y], axis=1)
    uneven = 1 - 0.05 * random.random((columns, 1))
    rows = [np.column_stack([out, np.full(columns, DEEP)]), np.column_stack([out * uneven, np.full(columns, top * 0.4)]),
            np.column_stack([out * uneven * 0.955, np.full(columns, top)])]
    side = Part("pad", np.array(rows), color=edge or color)
    cover = Part("pad", np.array([rows[-1], np.broadcast_to((0, 0, top + 0.01), (columns, 3))]), color=color)
    cover.outside = (0, 0, 1)
    return [side, cover]


# --- openings ----------------------------------------------------------------------------------------

def window(width, height, frame="wood_light", shutters=None):
    """Window drawn in the XY plane around zero. Returns the frame and, separately, the glowing glass."""
    w, h = width / 2, height / 2
    pieces = [box((0, -h - 0.05, 0.05), (width + 0.26, 0.10, 0.17), frame), box((0, h + 0.05, 0.03), (width + 0.18, 0.10, 0.13), frame),
              box((-w - 0.04, 0, 0.03), (0.09, height, 0.11), frame, 0), box((w + 0.04, 0, 0.03), (0.09, height, 0.11), frame, 0),
              box((0, 0, 0.02), (0.05, height, 0.06), frame, 0), box((0, 0, 0.02), (width, 0.05, 0.06), frame, 0)]
    if shutters:
        for side in (-1, 1):
            pieces.append(box((side * (w + 0.10 + width * 0.24), 0, 0.045), (width * 0.46, height + 0.04, 0.06), shutters))
    glass = tile((-w, -h), (w, h), 0.025, "wood_cut", 0.0)
    return pieces, [glass]


def door(width, height, color, frame, planks=4, handle="metal", iron=None):
    """Door drawn in the XY plane, standing on zero."""
    w = width / 2
    pieces = []
    for k in range(planks):
        x = -w + (k + 0.5) * width / planks
        pieces.append(box((x, height / 2, 0.02), (width / planks - 0.012, height, 0.08), color, 0.018))
    pieces += [box((side * (w + 0.07), height / 2 + 0.02, 0.05), (0.15, height + 0.04, 0.17), frame) for side in (-1, 1)]
    pieces.append(box((0, height + 0.09, 0.07), (width + 0.42, 0.19, 0.21), frame))
    if iron:
        pieces += [box((-0.03, y, 0.075), (width * 0.86, 0.09, 0.03), iron, 0) for y in (height * 0.22, height * 0.78)]
    pieces.append(box((w - 0.15, height * 0.48, 0.10), (0.07, 0.20, 0.09), handle, 0.02))
    return pieces


# --- tools ---------------------------------------------------------------------------------------------
# Drawn in the XY plane with the handle along Y, zero in the middle of the handle, thickness along Z.

def handle(length, color="wood_light", radius=0.035):
    return limb([(0, -length / 2, 0), (0, length / 2, 0)], [radius, radius * 0.9], color, 5, 2, foot=True)


def hammer(length=0.70, head=(0.36, 0.17, 0.16)):
    return [handle(length), box((0, length / 2 - 0.02, 0), head, "metal_dark", 0.03)]


def axe(length=0.85):
    top = length / 2 - 0.08
    blade = [(0.02, 0.09), (0.18, 0.12), (0.31, 0.22), (0.34, 0.0), (0.31, -0.20), (0.18, -0.10), (0.02, -0.08), (-0.10, -0.07), (-0.10, 0.08)]
    outline = [(x, y + top) for x, y in blade]
    colors = ["metal_dark", "metal", "metal", "metal", "metal", "metal_dark", "metal_dark", "metal_dark", "metal_dark", "metal_dark"]
    # the prism is pulled along X, so its section is turned into the drawing plane
    head = prism(outline, 0.09, colors, 0.02).moved(np.array([[0, 1, 0], [0, 0, 1], [1, 0, 0]], dtype=float))
    return [handle(length), head]


def saw(length=0.95):
    blade = [(-0.13, 0.20), (0.13, 0.20), (0.07, length), (-0.09, length)]
    plate = prism(blade, 0.035, ["metal"] * 5, 0).moved(np.array([[0, 1, 0], [0, 0, 1], [1, 0, 0]], dtype=float))
    grip = [box((0, 0.12, 0), (0.30, 0.16, 0.09), "wood_dark", 0.03), box((-0.09, 0.0, 0), (0.10, 0.22, 0.09), "wood_dark", 0.025)]
    return moved([plate] + grip, offset=(0, -length / 2, 0))


def pickaxe(length=0.85):
    top = length / 2 - 0.05
    head = limb([(-0.36, top - 0.14, 0), (0, top + 0.03, 0), (0.36, top - 0.14, 0)], [0.028, 0.068, 0.028], "metal_dark", 6, 6, foot=True)
    return [handle(length), head]

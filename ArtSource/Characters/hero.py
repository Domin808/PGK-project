"""Builds the settler: mesh, painted textures, skeleton, animations and FBX.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Characters/hero.py -- --out <folder> [--previews <folder>]

It writes Hero.fbx (model and seven clips from hero_animations.py), Hero_BaseColor.png, Hero_Normal.png and Hero_Mask.png (R metallic, G occlusion,
A smoothness). Everything is generated, so a change here and a second run is the whole workflow.

Units are metres, the character faces -Y in Blender and +Z in Unity. Its left side is +X and _L.
"""
import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..")]

import bpy
import numpy as np
from mathutils import Vector

import hero_animations
from lib import export, geometry as geo, scene, textures as tex
from lib.geometry import Part, curve, loft, mirrored, path, ribbon, round_ends, smoothstep, tube, unit

HEIGHT = 1.8
BODY, WORN, RIG, MATERIAL = "Hero_Body", "Worn_SatchelPack", "Hero_Rig", "M_Hero"

# --- skeleton -----------------------------------------------------------------------------------

HAT_CENTER = np.array([0, 0.005, 1.288])
HAT_TILT = 25
HAT_UP = np.array([0, np.sin(np.radians(HAT_TILT)), np.cos(np.radians(HAT_TILT))])
HAT_BACK = np.array([0, np.cos(np.radians(HAT_TILT)), -np.sin(np.radians(HAT_TILT))])

SHOULDER = np.array([0.185, 0.040, 0.775])
WRIST = np.array([0.412, 0.030, 0.545])
ELBOW = SHOULDER + (WRIST - SHOULDER) * 0.52 + [0, 0.012, 0]
KNUCKLES = np.array([0.446, 0.026, 0.435])
FINGERTIPS = np.array([0.434, 0.022, 0.352])
HIP = np.array([0.118, 0.012, 0.42])
KNEE = np.array([0.124, 0.000, 0.25])
ANKLE = np.array([0.128, 0.018, 0.09])
TOE_OUT = 13

# name: (parent, head, tail, direction of the bone's Z axis)
BONES = {
    "Root": (None, (0, 0, 0), (0, 0, 0.12), (0, -1, 0)),
    "Hips": ("Root", (0, 0, 0.42), (0, 0, 0.52), (0, -1, 0)),
    "Spine": ("Hips", (0, 0, 0.52), (0, 0, 0.65), (0, -1, 0)),
    "Chest": ("Spine", (0, 0, 0.65), (0, 0, 0.80), (0, -1, 0)),
    "Neck": ("Chest", (0, 0, 0.80), (0, 0, 0.88), (0, -1, 0)),
    "Head": ("Neck", (0, 0, 0.88), (0, 0, 1.40), (0, -1, 0)),
    "Pompom": ("Head", HAT_CENTER + HAT_UP * 0.36, HAT_CENTER + HAT_UP * 0.50, (0, -1, 0)),
    "Pack": ("Chest", (0, 0.19, 0.76), (0, 0.19, 0.60), (0, -1, 0)),
    "Satchel": ("Hips", (0.28, 0.03, 0.49), (0.30, 0.03, 0.35), (0, -1, 0)),
    "Shoulder_L": ("Chest", (0.06, 0.03, 0.775), SHOULDER, (0, -1, 0)),
    "UpperArm_L": ("Shoulder_L", SHOULDER, ELBOW, (0, -1, 0)),
    "LowerArm_L": ("UpperArm_L", ELBOW, WRIST, (0, -1, 0)),
    "Hand_L": ("LowerArm_L", WRIST, KNUCKLES, (0, -1, 0)),
    "Fingers_L": ("Hand_L", KNUCKLES, FINGERTIPS, (0, -1, 0)),
    "UpperLeg_L": ("Hips", HIP, KNEE, (0, -1, 0)),
    "LowerLeg_L": ("UpperLeg_L", KNEE, ANKLE, (0, -1, 0)),
    "Foot_L": ("LowerLeg_L", ANKLE, ANKLE + [0.03, -0.13, -0.06], (0, 0, 1)),
}


def build_rig():
    armature = bpy.data.armatures.new(RIG)
    rig = bpy.data.objects.new(RIG, armature)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (parent, head, tail, z_axis) in BONES.items():
        for side in ("L", "R") if name.endswith("_L") else ("",):
            flip = Vector((-1, 1, 1)) if side == "R" else Vector((1, 1, 1))
            bone = armature.edit_bones.new(name[:-1] + side if side else name)
            bone.head, bone.tail = Vector(head) * flip, Vector(tail) * flip
            bone.align_roll(Vector(z_axis))
            if parent:
                bone.parent = armature.edit_bones[parent[:-1] + side if parent.endswith("_L") else parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


# --- weights: every function takes points (n, 3) and returns {bone: weights} -----------------------

def torso_weights(p):
    x, z = p[:, 0], p[:, 2]
    spine = smoothstep(0.46, 0.58, z)
    chest = smoothstep(0.58, 0.72, z)
    legs = smoothstep(0.42, 0.28, z) * 0.16      # more would pull the fur of the hem into the coat
    left = smoothstep(-0.12, 0.12, x)
    return {"Hips": (1 - spine) * (1 - legs), "UpperLeg_L": (1 - spine) * legs * left,
            "UpperLeg_R": (1 - spine) * legs * (1 - left), "Spine": spine * (1 - chest), "Chest": chest}


def chain_weights(a, b, joint, direction, reach):
    """Bone a before the joint, bone b behind it, with a soft bend around it."""
    direction = unit(direction)

    def weights(p):
        w = smoothstep(-reach, reach, (p - joint) @ direction)
        return {a: 1 - w, b: w}
    return weights


sleeve_weights = chain_weights("UpperArm_L", "LowerArm_L", ELBOW, WRIST - SHOULDER, 0.055)
glove_weights = chain_weights("Hand_L", "Fingers_L", KNUCKLES, FINGERTIPS - WRIST, 0.035)
trouser_weights = chain_weights("UpperLeg_L", "LowerLeg_L", KNEE, (0, 0, -1), 0.03)
boot_weights = chain_weights("LowerLeg_L", "Foot_L", ANKLE + [0, 0, 0.02], (0, 0, -1), 0.03)
neck_weights = chain_weights("Chest", "Head", np.array([0, 0, 0.905]), (0, 0, 1), 0.045)


def cross_strap_weights(p):
    """The strap lies on the coat, and its end hangs with the satchel."""
    hang = smoothstep(0.535, 0.485, p[:, 2])
    return {**{bone: w * (1 - hang) for bone, w in torso_weights(p).items()}, "Satchel": hang}

# --- body surfaces that other pieces lie on ---------------------------------------------------------

HEAD_CHIN, HEAD_MIDDLE = 0.878, 1.140


def head_ring(z):
    """Half width, front depth, back depth and centre of the head at a height."""
    z = np.asarray(z, dtype=float)
    down = np.clip((HEAD_MIDDLE - z) / (HEAD_MIDDLE - HEAD_CHIN), 0, 1)
    up = np.clip((z - HEAD_MIDDLE) / 0.62, 0, 1)
    side = (1 - down ** 2.55) ** (1 / 2.3) * (1 - up ** 2.6) ** 0.5
    front = (1 - down ** 3.0) ** (1 / 2.4) * (1 - up ** 2.8) ** 0.5
    back = (1 - down ** 3.0) ** (1 / 2.6) * (1 - up ** 2.4) ** 0.5
    return 0.300 * side, 0.290 * front, 0.268 * back, -0.018 - 0.040 * down ** 2


def head_point(angle, z, lift=0.0):
    """Point on the head. Angle 0 is the face, 90 degrees the left ear."""
    angle, z = np.broadcast_arrays(np.asarray(angle, dtype=float), np.asarray(z, dtype=float))
    a, front, back, y = head_ring(z)
    s, c = np.sin(angle), np.cos(angle)
    n = 2 / 2.15
    depth = np.where(c > 0, front, back)
    return np.stack([(a + lift) * np.sign(s) * np.abs(s) ** n,
                     y - (depth + lift) * np.sign(c) * np.abs(c) ** n, z], axis=-1)


def face_point(x, z, lift=0.0):
    """Point on the front of the head seen at (x, z), and the direction out of the face."""
    def surface(x, z):
        a, front, _, y = head_ring(z)
        return y - front * np.maximum(1 - np.abs(x / a) ** 2.15, 1e-4) ** (1 / 2.15)
    x, z = np.broadcast_arrays(np.asarray(x, dtype=float), np.asarray(z, dtype=float))
    e = 0.004
    normal = unit(np.stack([(surface(x + e, z) - surface(x - e, z)) / (2 * e), -np.ones_like(x),
                            (surface(x, z + e) - surface(x, z - e)) / (2 * e)], axis=-1))
    return np.stack([x, surface(x, z), z], axis=-1) + normal * np.asarray(lift)[..., None], normal


BELT = 0.508
# height, half width, half depth, centre
TORSO = [(0.310, 0.268, 0.246, -0.020), (0.375, 0.260, 0.236, -0.020), (0.462, 0.246, 0.220, -0.020),
         (BELT, 0.242, 0.214, -0.020), (0.575, 0.246, 0.216, -0.020), (0.660, 0.240, 0.208, -0.018),
         (0.725, 0.222, 0.194, -0.012), (0.785, 0.192, 0.172, -0.006), (0.835, 0.150, 0.146, 0.000),
         (0.875, 0.105, 0.110, 0.005)]


def torso_point(angle, z, lift=0.0):
    """Point on the coat and the direction out of it. Angle 0 is the front, 90 degrees the left side."""
    angle, z, lift = np.broadcast_arrays(*(np.asarray(v, dtype=float) for v in (angle, z, lift)))

    def surface(angle, z):
        r = curve(TORSO, z.ravel()).reshape(z.shape + (3,))
        s, c = np.sin(angle), np.cos(angle)
        n = 2 / 2.3
        return np.stack([r[..., 0] * np.sign(s) * np.abs(s) ** n, r[..., 2] - r[..., 1] * np.sign(c) * np.abs(c) ** n,
                         z], axis=-1)
    e = 0.02
    around = surface(angle + e, z) - surface(angle - e, z)
    up = surface(angle, z + e / 4) - surface(angle, z - e / 4)
    normal = unit(np.cross(around, up))
    return surface(angle, z) + normal * lift[..., None], normal


# --- head -------------------------------------------------------------------------------------------

def face_patch(name, x, z, half_width, half_height, dome, columns, rings, angle=0.0, bend=0.0, exponent=2.0,
               taper=0.0, profile=lambda r: np.sqrt(1 - r ** 2), sink=0.003):
    """Rounded button that follows the face: eyes and brows."""
    grid = np.zeros((rings + 1, columns, 3))
    c, s = geo.ring(columns, exponent)
    for k, r in enumerate(np.linspace(0, 1, rings + 1) ** 0.8):
        u, w = c * r * half_width, s * r * half_height
        w = w * (1 - taper * u / half_width) - bend * (u / half_width) ** 2
        px = x + u * np.cos(angle) - w * np.sin(angle)
        pz = z + u * np.sin(angle) + w * np.cos(angle)
        grid[k] = face_point(px, pz, dome * profile(r) - sink * r ** 4)[0]
    part = Part(name, grid, weights="Head")
    part.outside = (0, -1, 0)
    return part


EYE = (0.1365, 1.157)
NOSE = 1.106


def build_head():
    parts = []
    # rows and columns are denser around the nose, which is a bump in the head itself
    heights = [HEAD_CHIN, 0.882, 0.897, 0.921, 0.955, 1.000, 1.048, 1.072, 1.090, 1.106, 1.122, 1.142, 1.185, 1.265, 1.365,
               1.480]
    half = np.radians([0, 2.4, 4.8, 7.4, 10.5, 16, 25, 36, 48, 61, 75, 89, 103, 117, 131, 146, 163, 180])
    angles = np.concatenate([half, geo.TAU - half[-2:0:-1]])
    grid = np.array([head_point(angles, z) for z in heights])
    distance = np.hypot(grid[..., 0] / 0.040, (grid[..., 2] - NOSE) / 0.034)
    bump = 0.041 * np.exp(-1.05 * distance ** 3.2) * (grid[..., 1] < 0)
    parts.append(Part("head", grid + bump[..., None] * np.array([0, -1, 0]), weights="Head"))

    ear_out, ear_face = unit([0.74, 0.67, 0]), unit([0.67, -0.74, 0])
    turn = np.arange(14) / 14 * geo.TAU
    ear = []
    for size, height in ((0, 0.006), (0.40, 0.008), (0.68, 0.021), (0.90, 0.023), (1.0, 0.002), (0.78, -0.024), (0, -0.032)):
        outline = np.outer(np.cos(turn) * 0.074 * size, ear_out) + np.outer(np.sin(turn) * 0.086 * size, (0, 0, 1))
        ear.append(np.array([0.320, 0.066, 1.090]) + outline + ear_face * height)
    ear = Part("ear_L", ear, weights="Head")
    parts += [ear, mirrored(ear)]

    eye = face_patch("eye_L", EYE[0], EYE[1], 0.0350, 0.0525, 0.010, 16, 3)
    brow = face_patch("brow_L", 0.152, 1.266, 0.069, 0.0235, 0.017, 16, 3, angle=np.radians(-7), bend=0.019,
                      exponent=2.5, taper=0.20, profile=lambda r: (1 - r ** 4) ** 0.5)
    parts += [eye, mirrored(eye), brow, mirrored(brow)]
    x = np.linspace(-1, 1, 9)
    line, normal = face_point(x * 0.061, 1.014 + 0.019 * np.abs(x) ** 2.2, 0.0005)
    size = 0.0046 * (0.25 + 0.75 * np.sqrt(np.maximum(1 - np.abs(x) ** 6, 0)))
    parts.append(Part("mouth", tube(line, normal, size, size * 0.8, 4), weights="Head"))
    return parts


def under_brim(y):
    """Height of the plane just under the brim, where hair disappears."""
    return HAT_CENTER[2] + (-0.035 - HAT_UP[1] * (y - HAT_CENTER[1])) / HAT_UP[2]


def build_hair():
    # lower edge of the hair around the head: (angle, height), sharp points are the tips of locks
    edge = [(43, 1.350), (52, 1.300), (61, 1.250), (69, 1.215), (73, 1.268), (77, 1.190), (82, 1.115), (86, 1.082),
            (91, 1.105), (97, 1.135), (104, 1.150), (111, 1.080), (117, 0.975), (124, 0.942), (132, 0.965),
            (141, 0.935), (150, 0.962), (160, 0.930), (170, 0.955), (180, 0.930)]
    edge += [(360 - a, z) for a, z in reversed(edge[:-1])]
    angle, low = np.radians([a for a, _ in edge]), np.array([z for _, z in edge])
    high = np.maximum(under_brim(head_point(angle, 1.2)[..., 1]), low + 0.004)
    tip = low < np.minimum(np.roll(low, 1), np.roll(low, -1))
    rows = []
    for share, lift in ((0.0, -0.004), (0.09, np.where(tip, 0.008, 0.021)), (0.45, np.where(tip, 0.028, 0.036)),
                        (1.0, 0.030)):
        z = low + (high - low) * share
        rows.append(head_point(angle, z, lift))
    hair = Part("hair", rows, closed=False, weights="Head")
    parts = [hair]

    def lock(name, points, width, lift):
        line = path([(x, 0, z) for x, z in points], 7)
        t = np.linspace(0, 1, 7)
        surface, normal = face_point(line[:, 0], line[:, 2], lift * (1 - t ** 3) + 0.002)
        half = width * np.maximum(1 - t ** 2.0, 0) ** 0.65
        return Part(name, tube(surface, normal, half, 0.004 + 0.021 * (1 - t ** 2) * (t < 1), 8),
                    texture="hair_lock", weights="Head")
    parts.append(lock("lock_a", [(-0.088, 1.400), (-0.070, 1.340), (-0.030, 1.306), (0.022, 1.268)], 0.064, 0.016))
    parts.append(lock("lock_b", [(0.045, 1.405), (0.066, 1.350), (0.103, 1.322), (0.146, 1.292)], 0.060, 0.014))
    parts.append(lock("lock_c", [(-0.160, 1.375), (-0.175, 1.335), (-0.192, 1.312), (-0.202, 1.290)], 0.030, 0.006))
    return parts


def hat_rings(profile, columns):
    """Rings around the axis of the hat: profile is (radius, height along the axis)."""
    r, h = np.asarray(profile, dtype=float).T
    return loft(HAT_CENTER + np.outer(h, HAT_UP), (1, 0, 0), HAT_BACK, r, r, columns)


def build_hat():
    t = np.radians([0, 12, 25, 38, 51, 64, 77, 90])
    crown = np.stack([0.383 * np.cos(t) ** 0.92, 0.402 * np.sin(t) - 0.005], axis=1)
    crown[-1, 0] = 0
    crown = hat_rings(crown, 36)
    puff = np.where(np.arange(36) % 3 == 0, 0.007, -0.003)[None, :, None]      # one ridge per cable
    axis = crown.mean(axis=1, keepdims=True)
    parts = [Part("hat_crown", crown + unit(crown - axis) * puff * smoothstep(0, 0.1, np.linalg.norm(crown - axis, axis=2))[..., None],
                  weights="Head")]
    brim = [(0.270, -0.050), (0.350, -0.084), (0.390, -0.078), (0.408, -0.040), (0.410, 0.015), (0.399, 0.062),
            (0.378, 0.080), (0.345, 0.066)]
    brim = hat_rings(brim, 36)
    puff = np.where(np.arange(36) % 2 == 1, 0.004, -0.004)[None, :, None]      # one bulge per ribbed panel
    axis = brim.mean(axis=1, keepdims=True)
    parts.append(Part("hat_brim", brim + unit(brim - axis) * puff, weights="Head"))

    # the pompom fills the height up to exactly 1.8 m
    radius, flat = 0.130, 0.118
    top = np.hypot(radius * HAT_UP[1], flat * HAT_UP[2])
    center = HAT_CENTER + HAT_UP * ((HEIGHT - top - HAT_CENTER[2]) / HAT_UP[2])
    t = np.radians([-90, -64, -45, -27, -9, 9, 27, 45, 64, 90])
    grid = loft(center + np.outer(np.sin(t) * flat, HAT_UP), (1, 0, 0), HAT_BACK, np.cos(t) * radius,
                np.cos(t) * radius, 22)
    grid[0], grid[-1] = grid[0].mean(axis=0), grid[-1].mean(axis=0)
    bumps = tex.noise(grid, 0.030, 5) - 0.5
    grid = center + (grid - center) * (1 + 0.13 * bumps[..., None])
    grid[..., 2] -= grid[..., 2].max() - HEIGHT
    parts.append(Part("pompom", grid, weights="Pompom"))
    return parts


# --- coat -------------------------------------------------------------------------------------------

def lumpy(grid, center, amount, size, seed):
    """Uneven fur: moves points away from the middle line of a tube."""
    bump = tex.noise(grid, size, seed) - 0.5
    return center + (grid - center) * (1 + amount * bump[..., None])


def fur_tube(name, line, normal, half_width, half_height, columns, closed_line=False, weights="Chest", lumps=0.30):
    grid = tube(line, normal, half_width, half_height, columns)
    grid = lumpy(grid, grid.mean(axis=1, keepdims=True), lumps, 0.055, 11)
    if closed_line:
        grid[-1] = grid[0]
    return Part(name, grid, weights=weights)


def build_coat():
    parts = []
    angles = np.arange(32) / 32 * geo.TAU
    rows = [np.broadcast_to((0, -0.02, 0.335), (32, 3)), torso_point(angles, 0.320)[0] * [0.86, 0.86, 1]]
    rows += [torso_point(angles, z)[0] for z in (0.320, 0.385, 0.462, 0.545, 0.610, 0.675, 0.740, 0.800, 0.875)]
    parts.append(Part("coat", rows, weights=torso_weights))
    # rolled shirt collar: closes the view under the chin when the head tilts back
    turn = np.arange(12) / 12 * geo.TAU
    ring = np.stack([np.sin(turn), -np.cos(turn)], axis=1)
    rows = [np.column_stack([ring * r + (0, 0.005), np.full(12, z)]) for r, z in ((0.108, 0.850), (0.116, 0.900), (0.108, 0.965))]
    parts.append(Part("neck", rows, weights=neck_weights))

    # one strip of fur: down the left front edge, all around the hem and up the right front edge
    corner = [(0.036, 0.466), (0.037, 0.428), (0.041, 0.390), (0.053, 0.359), (0.084, 0.341)]
    around = np.radians(np.linspace(28, 332, 27))
    x = np.array([p[0] for p in corner])
    corner_angle = np.arcsin(np.clip(x / 0.262, 0, 1) ** (2.3 / 2))
    angle = np.concatenate([corner_angle, around, geo.TAU - corner_angle[::-1]])
    z = np.concatenate([[p[1] for p in corner], np.full(27, 0.340), [p[1] for p in reversed(corner)]])
    line, normal = torso_point(angle, z, 0.006)
    ends = round_ends(len(line), 0.06)
    width = np.where(z > 0.355, 0.030, 0.039)
    parts.append(fur_tube("fur_hem", line, normal, width * ends, 0.029 * ends, 7, weights=torso_weights))

    line, normal = torso_point(0.0, np.linspace(0.530, 0.775, 6), 0.0)
    line[:, 0] = 0
    parts.append(Part("fur_front", tube(line, normal, 0.032, 0.016, 6, exponent=2.6, start=0.0), weights=torso_weights))

    keys = [(4, 0.006, -0.226, 0.752), (24, 0.072, -0.210, 0.802), (52, 0.158, -0.142, 0.851), (90, 0.208, 0.010, 0.884),
            (130, 0.166, 0.134, 0.896), (180, 0.0, 0.186, 0.898)]
    keys += [(360 - a, -x, y, z) for a, x, y, z in reversed(keys[:-1])]
    line = path([k[1:] for k in keys], 24)
    out = unit((line - [0, 0, 0.84]) * [1, 1, 0] + [0, 0, 0.09])
    share = round_ends(24, 0.10)
    grow = smoothstep(-0.21, -0.02, line[:, 1])
    parts.append(fur_tube("fur_collar", line, out, (0.050 + 0.012 * grow) * share, (0.040 + 0.017 * grow) * share, 9))

    for name, z in (("toggle_a", 0.716), ("toggle_b", 0.606)):
        x = np.array([-1, -0.98, -0.72, -0.5, 0.5, 0.72, 0.98, 1]) * 0.052
        r = np.array([0, 0.013, 0.0165, 0.0095, 0.0095, 0.0165, 0.013, 0])
        middle = torso_point(0.0, z, 0.026)[0]
        line = np.stack([x, np.full(8, middle[1]), np.full(8, z)], axis=1)
        parts.append(Part(name, loft(line, (0, 1, 0), (0, 0, 1), r, r, 7), texture="toggle", weights=torso_weights))
    return parts


def build_arms():
    parts = []
    axis = unit(WRIST - SHOULDER)
    across = unit(np.cross((0, 1, 0), axis))
    length = np.linalg.norm(WRIST - SHOULDER)
    # share of the arm, half thickness seen from the front, half thickness seen from the side
    keys = [(-0.30, 0, 0), (-0.26, 0.036, 0.046), (-0.14, 0.070, 0.086), (0.04, 0.086, 0.104), (0.25, 0.088, 0.109),
            (0.45, 0.085, 0.108), (0.62, 0.084, 0.105), (0.82, 0.080, 0.098), (1.02, 0.070, 0.086)]
    t, a, b = np.array(keys).T
    centers = SHOULDER + np.outer(t * length, axis) + np.outer(np.sin(np.clip(t, 0, 1) * np.pi) * 0.010, across)
    sleeve = Part("sleeve_L", loft(centers, across, (0, 1, 0), a, b, 14, 2.15), weights=sleeve_weights)
    parts += [sleeve, mirrored(sleeve)]

    turn = np.linspace(0, geo.TAU, 18)
    line = WRIST - axis * 0.006 + np.outer(np.cos(turn) * 0.064, across) + np.outer(np.sin(turn) * 0.078, (0, 1, 0))
    cuff = fur_tube("fur_cuff_L", line, np.broadcast_to(axis, line.shape), 0.036, 0.040, 8, closed_line=True,
                    weights="LowerArm_L", lumps=0.22)
    parts += [cuff, mirrored(cuff)]

    # palm and fingers in one mitten, slightly curled towards the body
    keys = [(0.394, 0.030, 0.560, 0.045, 0.055), (0.406, 0.028, 0.515, 0.050, 0.064), (0.421, 0.026, 0.470, 0.059, 0.079),
            (0.427, 0.024, 0.430, 0.060, 0.084), (0.423, 0.022, 0.392, 0.056, 0.079), (0.413, 0.021, 0.362, 0.043, 0.060),
            (0.406, 0.021, 0.349, 0.022, 0.032), (0.404, 0.021, 0.346, 0, 0)]
    keys = np.array(keys) + [0.015, 0, 0, 0, 0]
    hand = Part("glove_L", loft(keys[:, :3], (1, 0, 0), (0, 1, 0), keys[:, 3], keys[:, 4], 12, 2.2), weights=glove_weights)
    line = path([(0.398, -0.018, 0.500), (0.378, -0.056, 0.468), (0.368, -0.074, 0.436), (0.370, -0.074, 0.400)], 24)[[0, 7, 13, 18, 22, 23]] + [0.015, 0, 0]
    size = np.array([0.026, 0.031, 0.033, 0.030, 0.017, 0])
    thumb = Part("thumb_L", tube(line, (0, -1, 0), size, size, 8), texture="glove_L", weights="Hand_L")
    parts += [hand, mirrored(hand), thumb, mirrored(thumb)]
    return parts


def build_legs():
    parts = []
    turn = geo.tilt((0, 0, 1), TOE_OUT)

    def placed(part):
        part.moved(offset=(-ANKLE[0], 0, 0)).moved(turn).moved(offset=(ANKLE[0], 0, 0))
        parts.extend([part, mirrored(part)])

    z = np.array([0.410, 0.330, 0.280, 0.232, 0.185])
    trousers = loft(np.stack([np.full(5, ANKLE[0] - 0.004), np.full(5, 0.006), z], axis=1), (1, 0, 0), (0, 1, 0),
                    [0.094, 0.096, 0.095, 0.094, 0.078], [0.108, 0.106, 0.103, 0.101, 0.084], 12)
    placed(Part("trousers_L", trousers, weights=trouser_weights))

    # height, half width, front, back
    keys = [(0.030, 0.100, 0.168, 0.120), (0.058, 0.104, 0.174, 0.122), (0.086, 0.100, 0.160, 0.118),
            (0.108, 0.093, 0.128, 0.112), (0.127, 0.086, 0.094, 0.106), (0.152, 0.081, 0.080, 0.100),
            (0.190, 0.078, 0.076, 0.094)]
    angles = np.arange(16) / 16 * geo.TAU

    def foot(z, half, front, back, exponent=2.4):
        s, c = np.sin(angles), np.cos(angles)
        n = 2 / exponent
        return np.stack([ANKLE[0] + half * np.sign(s) * np.abs(s) ** n,
                         0.006 - np.where(c > 0, front, back) * np.sign(c) * np.abs(c) ** n, np.full(16, z)], axis=1)
    placed(Part("boot_L", [foot(*k) for k in keys], weights=boot_weights))
    sole = [np.broadcast_to((ANKLE[0], 0, 0.0), (16, 3)), foot(0.0, 0.098, 0.168, 0.120), foot(0.006, 0.108, 0.180, 0.129),
            foot(0.030, 0.109, 0.181, 0.130), foot(0.037, 0.095, 0.164, 0.116)]
    placed(Part("sole_L", sole, weights="Foot_L"))

    # the fur stays open at the front, where the tongue and the laces are
    turn_fur = np.radians(np.linspace(32, 328, 14))
    line = np.stack([ANKLE[0] + 0.079 * np.sin(turn_fur), 0.006 - 0.086 * np.cos(turn_fur), np.full(14, 0.183)], axis=1)
    out = unit((line - [ANKLE[0], 0.006, 0.183]))
    ends = round_ends(14, 0.16)
    placed(fur_tube("fur_boot_L", line, out, 0.034 * ends, 0.027 * ends, 7, weights="LowerLeg_L"))
    tongue = path([(ANKLE[0], -0.088, 0.120), (ANKLE[0], -0.086, 0.160), (ANKLE[0], -0.090, 0.200), (ANKLE[0], -0.084, 0.212)], 4)
    placed(Part("tongue_L", tube(tongue, (0, -1, 0), [0.030, 0.036, 0.036, 0], [0.010, 0.012, 0.012, 0], 6),
                texture="boot_plain", weights="LowerLeg_L"))
    for name, low, high in (("lace_a_L", 0.112, 0.128), ("lace_b_L", 0.134, 0.150)):
        for side in (1, -1):
            px = np.array([-0.048, 0.0, 0.048]) * side
            pz = np.array([low, (low + high) / 2, high])
            front = curve([(k[0], k[2]) for k in keys], pz) * (1 - 0.35 * np.abs(px / 0.085) ** 2)
            line = np.stack([ANKLE[0] + px, 0.006 - front - 0.007, pz], axis=1)
            placed(Part(name, tube(line, (0, -0.8, 0.6), 0.0065, 0.0065, 4), texture="lace", weights="LowerLeg_L"))
    return parts


def build_belt():
    angles = np.arange(30) / 30 * geo.TAU
    rows = [torso_point(angles, z, lift)[0] for z, lift in ((BELT - 0.040, 0.0), (BELT - 0.036, 0.013), (BELT + 0.036, 0.013), (BELT + 0.040, 0.0))]
    parts = [Part("belt", rows, weights=torso_weights)]

    middle, _ = torso_point(0.0, BELT, 0.024)
    turn = np.arange(17) / 16 * geo.TAU + np.pi / 16
    c, s = np.cos(turn), np.sin(turn)
    square = lambda v: np.sign(v) * np.abs(v) ** 0.36
    line = np.stack([0.050 * square(c), np.full(17, middle[1]) + 0.004 * np.abs(square(c)), BELT + 0.044 * square(s)], axis=1)
    frame = tube(line, (0, -1, 0), 0.0110, 0.0110, 5, start=np.pi / 10)
    frame[-1] = frame[0]
    parts.append(Part("buckle", frame, weights="Hips"))      # metal stays rigid
    pin = np.stack([np.array([-0.052, -0.048, -0.01, 0.014]), np.full(4, middle[1] - 0.010), np.full(4, BELT)], axis=1)
    parts.append(Part("buckle_pin", tube(pin, (0, -1, 0), [0, 0.0085, 0.0065, 0], [0, 0.0085, 0.0065, 0], 5),
                      texture="buckle", weights="Hips"))

    angle = np.radians([8, 16, 25, 33, 39, 41])
    line, normal = torso_point(angle, BELT + np.array([0, -0.001, -0.006, -0.014, -0.022, -0.025]), [0.020, 0.022, 0.021, 0.020, 0.018, 0.017])
    parts.append(Part("belt_tail", ribbon(line, normal, [0.032, 0.032, 0.032, 0.031, 0.022, 0.006], 0.009),
                      closed=False, texture="belt_tail", weights=torso_weights))
    line, normal = torso_point(np.radians([26, 26.5, 27, 27]), BELT - np.array([0.028, 0.055, 0.078, 0.088]), [0.010, 0.012, 0.010, 0.006])
    parts.append(Part("belt_tag", ribbon(line, normal, [0.022, 0.024, 0.019, 0.006], 0.009), closed=False,
                      texture="belt_tail", weights=torso_weights))
    return parts


# --- satchel, pack and bedroll: hidden until the hero finds them ---------------------------------------

def strap(name, points, half_width, count, lift, tail=(), weights=torso_weights):
    """Leather strap on the coat through points (angle in degrees, height).

    tail: further points in space, given as (position, direction out), where the strap leaves the coat.
    """
    angle, z = np.array(points, dtype=float).T
    s = np.linspace(0, len(points) - 1, count)
    keys = np.arange(len(points))
    angle = curve(np.stack([keys, np.radians(angle)], axis=1), s)
    z = curve(np.stack([keys, z], axis=1), s)
    line, normal = torso_point(angle, z, lift)
    for position, direction in tail:
        line, normal = np.vstack([line, position]), np.vstack([normal, unit(direction)])
    return Part(name, ribbon(line, normal, half_width, 0.010), closed=False, texture="strap", weights=weights)


def build_worn():
    parts = []
    lift = 0.008 + 0.016 * smoothstep(0.60, 0.56, np.linspace(0.835, 0.530, 13))
    parts.append(strap("strap_cross", [(-62, 0.806), (-46, 0.775), (-26, 0.728), (-3, 0.672), (22, 0.614), (44, 0.566),
                                       (60, 0.530)], 0.025, 13, lift,
                       tail=[((0.268, -0.104, 0.500), (0.65, -0.60, 0.45)), ((0.292, -0.070, 0.466), (0.95, -0.15, 0.3)),
                             ((0.298, -0.058, 0.425), (1, 0, 0.1))], weights=cross_strap_weights))
    parts.append(strap("strap_cross_back", [(-62, 0.806), (-100, 0.808), (-140, 0.775), (-190, 0.690), (-228, 0.600),
                                            (-244, 0.550)], 0.025, 9, 0.012,
                       tail=[((0.268, 0.150, 0.504), (0.60, 0.65, 0.45)), ((0.296, 0.124, 0.466), (0.95, 0.15, 0.3)),
                             ((0.302, 0.112, 0.425), (1, 0, 0.1))], weights=cross_strap_weights))
    side = strap("strap_pack_L", [(55, 0.806), (52, 0.765), (53, 0.700), (62, 0.638), (84, 0.596), (112, 0.588), (140, 0.600), (170, 0.625)],
                 0.027, 14, 0.005)
    parts += [side, mirrored(side)]

    # satchel on the left hip
    turn = geo.tilt((0, 0, 1), -7) @ geo.tilt((0, 1, 0), -5)
    hip = np.array([0.300, 0.030, 0.386])
    z = np.array([-0.125, -0.121, -0.098, 0.0, 0.075, 0.098, 0.104])
    thick = np.array([0, 0.028, 0.040, 0.041, 0.037, 0.022, 0])
    wide = np.array([0, 0.118, 0.142, 0.148, 0.141, 0.124, 0])
    bag = loft(np.stack([np.zeros(7), np.zeros(7), z], axis=1), (1, 0, 0), (0, 1, 0), thick, wide, 14, 4.0)
    parts.append(Part("satchel", bag, weights="Satchel").moved(turn, hip))
    # flap: from behind the top edge, over it and down the outer side
    down = np.array([(-0.026, 0.094), (0.000, 0.111), (0.034, 0.096), (0.048, 0.052), (0.051, 0.000), (0.049, -0.034), (0.040, -0.038)])
    across = np.array([-1, -0.93, -0.5, 0, 0.5, 0.93, 1])
    flap = np.zeros((7, 7, 3))
    for r, (fx, fz) in enumerate(down):
        rounding = 0.020 * np.abs(across) ** 4 * (r / 6) ** 2
        flap[r, :, 0] = fx - 0.020 * (np.abs(across) > 0.99)
        flap[r, :, 1] = across * np.interp(r, [0, 2, 6], [0.128, 0.150, 0.146])
        flap[r, :, 2] = fz + rounding
    flap = Part("satchel_flap", flap, closed=False, weights="Satchel")
    flap.outside = (1, 0, 0.3)
    parts.append(flap.moved(turn, hip))
    clasp = loft([(0.046, 0, -0.024), (0.058, 0, -0.024), (0.060, 0, -0.024)], (0, 1, 0), (0, 0, 1), [0.019, 0.016, 0],
                 [0.022, 0.018, 0], 8, 4.0, start=np.pi / 8)
    parts.append(Part("clasp", clasp, texture="buckle", weights="Satchel").moved(turn, hip))

    # canvas sack
    keys = np.array([(0.418, 0.300, 0, 0), (0.424, 0.300, 0.080, 0.055), (0.450, 0.298, 0.142, 0.094), (0.505, 0.296, 0.184, 0.120),
                     (0.570, 0.292, 0.194, 0.124), (0.640, 0.284, 0.176, 0.112), (0.700, 0.272, 0.132, 0.090), (0.745, 0.262, 0.090, 0.070)])
    centers = np.stack([np.zeros(8), keys[:, 1], keys[:, 0]], axis=1)
    sack = loft(centers, (1, 0, 0), (0, 1, 0), keys[:, 2], keys[:, 3], 16, 2.2)
    parts.append(Part("sack", sack, weights="Pack"))

    def on_sack(x, z, lift):
        half, depth, middle = curve(keys[:, [0, 2, 3, 1]], np.atleast_1d(z)).T
        y = middle + depth * np.maximum(1 - np.abs(np.asarray(x) / half) ** 2.2, 0.02) ** (1 / 2.2)
        return np.stack([np.broadcast_to(x, y.shape), y + lift, np.broadcast_to(z, y.shape)], axis=1)

    roll_center, roll = np.array([0, 0.285, 0.812]), 0.086
    x = np.array([-0.206, -0.206, -0.208, -0.196, -0.070, 0.070, 0.196, 0.208, 0.206, 0.206])
    r = np.array([0, 0.045, 0.074, 0.086, 0.083, 0.083, 0.086, 0.074, 0.045, 0])
    parts.append(Part("bedroll", loft(roll_center + np.outer(x, (1, 0, 0)), (0, 1, 0), (0, 0, 1), r, r, 14), weights="Pack"))

    def rope(name, line, normal):
        return Part(name, tube(line, normal, 0.0125, 0.0125, 5), texture="rope", weights="Pack")
    turn_rope = np.linspace(0, geo.TAU, 13)
    for name, px in (("rope_roll_a", -0.090), ("rope_roll_b", 0.090)):
        line = roll_center + np.stack([np.full(13, px), np.cos(turn_rope) * 0.090, np.sin(turn_rope) * 0.090], axis=1)
        parts.append(rope(name, line, unit(line - roll_center - [px, 0, 0])))
        parts[-1].grid[-1] = parts[-1].grid[0]
    for name, side in (("rope_cross_a", 1), ("rope_cross_b", -1)):
        px, pz = np.linspace(-0.118, 0.176, 10) * side, np.linspace(0.715, 0.470, 10)
        parts.append(rope(name, on_sack(px, pz, 0.006 + 0.007 * (side > 0) * np.exp(-((np.arange(10) - 4) / 2.0) ** 2)), (0, 1, 0)))
    px = np.linspace(-0.128, 0.128, 8)
    parts.append(rope("rope_top", on_sack(px, np.full(8, 0.722) - 0.10 * px ** 2, 0.010), (0, 1, 0)))
    return parts


# --- textures ------------------------------------------------------------------------------------------

def fur_paint(s, light="fur", dark="fur_shade"):
    warp = np.stack([tex.noise(s.p, 0.024, k) for k in (1, 2, 3)], axis=2) - 0.5
    big, tone = tex.clumps(s.p + warp * 0.022, 0.027, 21)
    small, _ = tex.clumps(s.p + warp * 0.012, 0.012, 31)
    curls = 0.60 * np.clip(1 - big ** 2, 0, 1) + 0.40 * np.clip(1 - small ** 2, 0, 1)
    soft = 0.65 * tex.noise(s.p + warp * 0.03, 0.017, 24) + 0.35 * tex.noise(s.p + warp * 0.02, 0.008, 25)
    height = 0.45 * curls + 0.55 * soft
    shade = smoothstep(0.22, 0.66, height)
    return tex.Paint(tex.mix(dark, light, 0.26 + 0.72 * shade + 0.12 * (tone - 0.5)), height * 0.015, 0.04)


def wool(s, height, relief, light="hat", dark="hat_dark"):
    fibre = tex.noise(s.p, 0.0045, 7) - 0.5
    tone = tex.noise(s.p, 0.06, 8) - 0.5
    shade = np.clip(height / relief, 0, 1) ** 0.8
    return tex.Paint(tex.mix(dark, light, 0.10 + 0.88 * shade + 0.10 * fibre + 0.12 * tone), (height + fibre * 0.0008) * 1.25, 0.05)


def braid(across, along, period, slant):
    """V-shaped, leaf-like stitches. across: 0 in the middle of the braid, 1 at its edge."""
    length = 2 * np.clip(across, 0, 1) - 1
    phase = along / period - slant * across
    side = 2 * (phase - np.round(phase))
    width = np.clip(1 - np.abs(length) ** 2.6, 0, 1) ** 0.5
    leaf = np.clip(1 - (side / np.maximum(width, 1e-3)) ** 2, 0, 1) ** 0.5
    return leaf * width ** 0.6 * (across < 1)


def paint_crown(s):
    x = np.abs(2 * ((s.u * 12 + 0.5) % 1) - 1) / 0.80
    cable = braid(x, s.along, 0.080, 1.15) * 0.020 + 0.004 * np.clip(1 - x ** 2, 0, 1) * (x < 1)
    rib = 0.0040 + 0.0035 * np.abs(np.sin(np.pi * s.along / 0.017))
    return wool(s, np.where(x < 1, cable, rib * smoothstep(1.0, 1.08, x)), 0.021)


def paint_brim(s):
    x = np.abs(2 * ((s.u * 18) % 1) - 1)
    inner = braid(x / 0.54, s.along, 0.034, 0.9) * 0.0075 + 0.001
    ribs = 0.0085 * np.sqrt(np.abs(np.sin(np.pi * np.clip((x - 0.56) / 0.40, 0, 1))))
    return wool(s, np.where(x < 0.54, inner, np.where(x < 0.96, ribs, 0)), 0.0085)


def paint_pompom(s):
    distance, tone = tex.clumps(s.p, 0.027, 41)
    height = np.sqrt(np.clip(1 - (distance / 0.82) ** 2, 0, 1))
    result = wool(s, height * 0.014, 0.014)
    result.color = tex.mix(result.color, "hat_dark", 0.22 * tone)
    return result


def paint_skin(s):
    color = tex.solid(s, "skin")
    for side in (1, -1):
        cheek = np.exp(-(((s.x - side * 0.235) / 0.075) ** 2 + ((s.z - 1.065) / 0.055) ** 2)) * (s.y < 0)
        color = tex.mix(color, "skin_blush", 0.42 * cheek)
    tip = np.exp(-(s.x / 0.034) ** 2 - ((s.z - NOSE + 0.004) / 0.028) ** 2) * (s.y < 0)
    color = tex.mix(color, "skin_blush", 0.40 * tip)
    ball = np.hypot(s.x / 0.035, (s.z - NOSE) / 0.030)
    height = 0.009 * np.exp(-0.9 * ball ** 4) * (s.y < 0)          # sharpens the nose modelled in the mesh
    return tex.Paint(color, height, 0.28)


def paint_ear(s):
    inner = np.exp(-((s.v / 0.36) ** 2))
    return tex.Paint(tex.mix("skin", "skin_blush", 0.62 * inner), None, 0.28)


def paint_eye(s):
    sheen = np.exp(-(((s.x - EYE[0]) / 0.018) ** 2 + ((s.z - EYE[1] - 0.030) / 0.013) ** 2))
    return tex.Paint(tex.mix("eye", "#7A6A62", 0.50 * sheen), None, 0.35)


def paint_hair(s):
    strands = tex.noise(np.stack([s.x, s.y, s.z * 0.12], axis=2), 0.016, 51)
    return tex.Paint(tex.mix("hair", "#7A4C31", 0.45 * (strands - 0.35)), strands * 0.0030, 0.22)


def paint_coat(s):
    angle = np.arctan2(s.x, -(s.y + 0.02))
    size = 0.137                                     # 11 panels around the coat, one seam at the front
    around = angle * 11 / geo.TAU
    upright = np.abs(around - np.round(around)) * size
    level = np.min([np.abs(s.z - z) for z in (0.665, 0.785)], axis=0)
    level = np.where(s.z < BELT + 0.04, 1.0, level)
    seam = np.minimum(upright, level)
    puff = np.sqrt(np.clip(np.minimum(upright, 0.055) / 0.055, 0, 1)) * np.sqrt(np.clip(np.minimum(level, 0.055) / 0.055, 0, 1))
    return quilt(s, seam, puff, opening=True)


def quilt(s, seam, puff, opening=False):
    wrinkle = tex.noise(s.p, 0.035, 61) - 0.5
    pinch = np.exp(-(seam / 0.016) ** 2) * (tex.noise(s.p, 0.012, 62) - 0.5)
    height = 0.018 * puff + 0.0025 * wrinkle + 0.0030 * pinch
    line = np.exp(-(seam / 0.0036) ** 2)
    shade = np.exp(-(seam / 0.020) ** 2)
    color = tex.mix("coat", "coat_stitch", 0.22 * shade + 0.62 * line - 0.10 * wrinkle)
    if opening:
        # the shirt shows above the top toggle, and the coat is open below the belt
        neck = (np.abs(s.x) < (s.z - 0.752) * 0.95) & (s.y < 0)
        gap = (np.abs(s.x) < 0.016 + 0.5 * np.clip(0.39 - s.z, 0, 1)) & (s.y < 0) & (s.z < 0.47)
        gap |= (s.x / 0.268) ** 2 + ((s.y + 0.02) / 0.246) ** 2 < 0.95 * (s.z < 0.34)
        color = np.where(neck[..., None], tex.palette.rgb("shirt"), color)
        color = np.where(gap[..., None], tex.palette.rgb("#2B211A"), color)
        height = np.where(neck | gap, 0, height)
    return tex.Paint(color, height, 0.22)


def paint_sleeve(s):
    axis = unit(WRIST - SHOULDER)
    along = (s.p - SHOULDER) @ axis
    level = np.min([np.abs(along - v) for v in (-0.02, 0.108, 0.236)], axis=0)
    around = s.u * 5 + 0.25 + along * 0.8
    upright = np.abs(around - np.round(around)) * 0.118
    puff = np.sqrt(np.clip(np.minimum(upright, 0.055) / 0.055, 0, 1)) * np.sqrt(np.clip(np.minimum(level, 0.055) / 0.055, 0, 1))
    return quilt(s, np.minimum(upright, level), puff)


def leather(color, dark, smoothness=0.22, edge=0.0, grain=0.0004):
    def paint(s):
        tone = tex.noise(s.p, 0.045, 71) * 0.7 + tex.noise(s.p, 0.014, 72) * 0.3
        height = tex.noise(s.p, 0.006, 73) * grain
        worn = 0.45 * (0.60 - tone)
        if edge:
            side = np.minimum(s.u, 1 - s.u)
            worn = worn + 0.55 * np.exp(-((side - edge) / 0.018) ** 2)
            height = height - 0.0020 * np.exp(-((side - edge) / 0.018) ** 2)
        return tex.Paint(tex.mix(color, dark, worn), height, smoothness)
    return paint


def paint_boot(s):
    result = leather("boot", "#5E3322", 0.36)(s)
    cap = np.abs(s.z - 0.092 - 0.35 * (s.y + 0.095))
    seam = np.exp(-(cap / 0.0035) ** 2) * (s.y < -0.045)
    result.color = tex.mix(result.color, "#5E3322", 0.75 * seam)
    result.height = result.height - 0.002 * seam
    return result


def paint_sole(s):
    groove = np.abs(np.sin(s.u * np.pi * 26)) ** 0.5
    side = (s.z < 0.016) & (s.z > 0.0005)
    return tex.Paint(tex.mix("sole", "#2B1F17", np.where(side, 0.7 * (1 - groove), 0)), np.where(side, groove * 0.002, 0.002), 0.12)


def paint_belt(s):
    result = leather("belt", "#4C2817", 0.34)(s)
    edge = np.exp(-((np.abs(s.z - BELT) - 0.030) / 0.0028) ** 2)
    hole = (((s.x + 0.105) / 0.006) ** 2 + ((s.z - BELT) / 0.006) ** 2 < 1) & (s.y < 0)
    result.color = tex.mix(result.color, "#3A1D11", np.maximum(0.6 * edge, hole))
    result.height = result.height - 0.0015 * edge - 0.003 * hole
    return result


def paint_metal(s):
    return tex.Paint(tex.mix("metal", "metal_dark", 0.18 * tex.noise(s.p, 0.012, 81)), None, 0.50, 0.0)


def paint_canvas(color, dark, folds=None):
    def paint(s):
        across = np.arctan2(s.x, s.y - 0.29) * 0.17
        weave = (np.sin(across * np.pi / 0.0032) * 0.5 + 0.5) * 0.5 + (np.sin(s.z * np.pi / 0.0032) * 0.5 + 0.5) * 0.5
        tone = tex.noise(s.p, 0.05, 91) - 0.5
        height, shade = weave * 0.0008, 0.22 * (1 - weave) - 0.5 * tone
        if folds:
            crease = tex.noise(np.stack([across, across * 0, s.z * 0.10], axis=2), 0.020, 92)
            strength = smoothstep(0.56, 0.70, s.z)
            height = height + crease * 0.012 * strength
            shade = shade + 0.7 * strength * (0.5 - crease)
        return tex.Paint(tex.mix(color, dark, shade), height, 0.06)
    return paint


def paint_bedroll(s):
    radius = np.hypot(s.y - 0.285, s.z - 0.812)
    turn = np.arctan2(s.z - 0.812, s.y - 0.285) / geo.TAU
    winding = (radius / 0.0245 + np.sign(s.x) * turn) % 1
    groove = np.exp(-((np.minimum(winding, 1 - winding)) / 0.13) ** 2)
    cap = smoothstep(0.196, 0.203, np.abs(s.x))
    crease = tex.noise(np.stack([s.x * 0.35, s.y, s.z], axis=2), 0.022, 95)
    height = np.where(cap > 0.5, -0.008 * groove, 0.006 * crease)
    shade = np.where(cap > 0.5, 0.75 * groove, 0.55 * (0.62 - crease))
    return tex.Paint(tex.mix("bedroll", "#8C7350", shade), height, 0.06)


def paint_rope(s):
    strand = np.abs(np.sin(np.pi * (s.along / 0.026 + s.u * 1.0)))
    return tex.Paint(tex.mix("#7E5A36", "rope", 0.15 + 0.85 * strand), strand * 0.006, 0.08)


def plain(color, smoothness=0.1):
    return lambda s: tex.Paint(tex.solid(s, color), None, smoothness)


# area: (width and height in a 2048 atlas, painter)
SURFACES = {
    "hat_crown": ((1200, 420), paint_crown), "hat_brim": ((1200, 230), paint_brim), "pompom": ((420, 230), paint_pompom),
    "coat": ((848, 420), paint_coat), "head": ((512, 420), paint_skin), "ear_L": ((96, 96), paint_ear),
    "eye_L": ((96, 64), paint_eye), "brow_L": ((96, 64), paint_hair),
    "mouth": ((32, 64), plain("#7E3F28", 0.2)), "neck": ((128, 48), plain("shirt", 0.1)), "hair": ((420, 230), paint_hair), "hair_lock": ((128, 128), paint_hair),
    "fur_hem": ((180, 1010), fur_paint), "fur_collar": ((230, 600), fur_paint), "fur_front": ((96, 180), fur_paint),
    "fur_cuff_L": ((200, 420), fur_paint), "fur_boot_L": ((180, 360), fur_paint),
    "sleeve_L": ((420, 280), paint_sleeve), "glove_L": ((300, 180), leather("glove", "#4A281C", 0.24)),
    "trousers_L": ((230, 110), leather("trousers", "#352D24", 0.08)), "boot_L": ((420, 180), paint_boot),
    "sole_L": ((420, 80), paint_sole), "boot_plain": ((80, 80), leather("boot", "#5E3322", 0.36)),
    "lace": ((40, 64), plain("#5B3524", 0.15)), "toggle": ((64, 96), leather("belt", "#4C2817", 0.3)),
    "belt": ((760, 80), paint_belt), "belt_tail": ((96, 160), leather("belt", "#4C2817", 0.24, edge=0.24)),
    "buckle": ((64, 160), paint_metal), "strap": ((64, 420), leather("strap", "#4E2A1C", 0.22, edge=0.20)),
    "satchel": ((420, 230), leather("satchel", "#6B3820", 0.22)),
    "satchel_flap": ((256, 200), leather("satchel", "#6B3820", 0.22, edge=0.07)),
    "sack": ((512, 256), paint_canvas("canvas", "#7E6746", folds=True)), "bedroll": ((360, 360), paint_bedroll),
    "rope": ((48, 360), paint_rope),
}


def paint_textures(parts, objects, folder, size):
    closed = {p.texture: p.closed for p in reversed(parts)}
    placed = tex.pack({name: SURFACES[name][0] for name in closed}, size)
    color, normal, mask = tex.paint(parts, {n: SURFACES[n][1] for n in closed}, placed, size)
    occlusion = tex.bake_occlusion(objects, placed, size, closed)
    for name in ("eye_L", "brow_L", "mouth"):    # these melt into the face, a dark rim would outline them
        x, y, w, h = placed[name]
        occlusion[y:y + h, x:x + w] = 1
    # these are dark only as long as the arms hang still, so their contact shadows stay light
    for name in ("coat", "sleeve_L", "glove_L", "belt", "strap", "satchel", "satchel_flap"):
        x, y, w, h = placed[name]
        occlusion[y:y + h, x:x + w] = 1 - (1 - occlusion[y:y + h, x:x + w]) * 0.55
    # contact shadows are warm brown instead of grey, like on the character card
    shadow = np.array([0.50, 0.36, 0.33], dtype=np.float32)
    depth = np.clip((1 - occlusion) * 1.05, 0, 0.9)[..., None]
    color = color * (1 - depth * (1 - shadow))
    mask[..., 1] = occlusion
    files = {kind: os.path.join(folder, "Hero_%s.png" % kind) for kind in ("BaseColor", "Normal", "Mask")}
    tex.save(files["BaseColor"], color)
    tex.save(files["Normal"], normal, color=False)
    tex.save(files["Mask"], mask, color=False)
    return files


# --- assembly -------------------------------------------------------------------------------------------

def build(folder, texture_size=2048):
    """Creates the rig, both skinned meshes and the textures. Returns (rig, body, worn, material)."""
    body_parts = build_head() + build_hair() + build_hat() + build_coat() + build_arms() + build_legs() + build_belt()
    worn_parts = build_worn()
    parts = body_parts + worn_parts
    placed = tex.pack({p.texture: SURFACES[p.texture][0] for p in parts}, texture_size)
    areas = tex.uv_areas(placed, texture_size)
    body = geo.build(BODY, body_parts, areas=areas)
    worn = geo.build(WORN, worn_parts, areas=areas)
    files = paint_textures(parts, [body, worn], folder, texture_size)
    material = scene.textured_material(MATERIAL, files["BaseColor"], files["Normal"], files["Mask"])
    rig = build_rig()
    for obj in (body, worn):
        obj.data.materials.append(material)
        obj.data.attributes.remove(obj.data.attributes["mirrored"])
        obj.parent = rig
        modifier = obj.modifiers.new("Armature", "ARMATURE")
        modifier.object = rig
    return rig, body, worn, material


def main():
    options = export.arguments(__doc__, texture_size=(2048, "size of the square textures in pixels"))
    scene.reset()
    rig, body, worn, _ = build(options.out, options.texture_size)
    made = hero_animations.add_to(rig)
    target = os.path.join(options.out, "Hero.fbx")
    export.fbx(target, [rig, body, worn], animations=True)
    print("triangles: %s %d, %s %d" % (BODY, geo.triangle_count(body), WORN, geo.triangle_count(worn)))
    print("wrote", target)
    if options.previews:
        import hero_animation_previews
        import hero_previews
        hero_animation_previews.render_all(rig, body, worn, made, options.previews)
        hero_previews.render_all(rig, body, worn, options.previews)


if __name__ == "__main__":
    main()

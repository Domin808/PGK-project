"""Animations of the settler: seven looping clips on the skeleton from hero.py.

Every clip is a short table of key poses. The computer fills in the rest: it blends the poses, keeps the
boots on the ground, puts both hands on the tool and lets the pompom, the satchel and the pack swing.

Directions are the model's own: X is its left, -Y its front, Z up. Metres and degrees.
The tool channels describe the shaft, not the hand: `az` turns it to the left, `el` lifts it (0 points
forward, 90 up), `edge` rolls the blade (0 down, 90 to the left).
"""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

FPS = 60
WALK_SPEED = 4.5            # metres per second, the same as in the game
BIND_POSE = "BindPose"      # sorted by name, it comes before the clips; the importer in Unity skips it
HIT = 0.60                  # share of the cycle at which Chop, Mine and Build strike

# where the shaft lies in the right hand, in the bone's own axes; the left hand is its mirror image
GRIP_R, GRIP_L = Vector((-0.055, 0.115, 0)), Vector((0.055, 0.115, 0))
LEFT_HAND = -0.18           # the left hand holds the shaft this far below the right one
CLOSED = 75                 # finger bend that closes a glove around a 4-5 cm shaft

PITCH, ROLL, TURN = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
UP, FRONT = Vector((0, 0, 1)), Vector((0, -1, 0))


# --- key poses -----------------------------------------------------------------------------------------
# (share of the cycle, {channel: value}[, "hit"]). A channel may skip poses. "hit" arrives at full speed and
# stops dead; everything else eases in and out. The last pose blends into the first one.

# where the boots stand unless the clip says otherwise
STANCE = {"foot_L.x": 0.035, "foot_L.y": -0.07, "foot_R.x": -0.045, "foot_R.y": 0.07,
          "foot_L.turn": 4, "foot_R.turn": -14}

IDLE = [
    (0.00, {"hips.x": 0.014, "hips.z": -0.014, "hips.roll": 1.2, "chest.pitch": 1.5, "chest.z": 0.0, "arms": 0,
            "head.turn": 0, "head.pitch": 2, "head.roll": -1.5}),
    (0.22, {"hips.z": -0.002, "chest.pitch": -2.5, "chest.z": 0.010, "arms": 1, "head.turn": 13, "head.pitch": -2}),
    (0.38, {"head.turn": 14}),
    (0.50, {"hips.x": -0.014, "hips.z": -0.014, "hips.roll": -1.2, "chest.pitch": 1.5, "chest.z": 0.0, "arms": 0,
            "head.turn": 2, "head.pitch": 2, "head.roll": 1.5}),
    (0.72, {"hips.z": -0.002, "chest.pitch": -2.5, "chest.z": 0.010, "arms": 1, "head.turn": -13, "head.pitch": -2}),
    (0.88, {"head.turn": -14}),
]

# With both hands on the shaft the body turns to the left by about as much as the tool points to the right.
# That is why `hips`, `spine` and `chest` turn while `tool.az` has the opposite sign.
CHOP = [
    (0.00, {"hips.turn": 0, "hips.x": 0.0, "hips.y": 0.015, "hips.z": -0.03, "hips.pitch": 3,
            "spine.turn": 0, "chest.turn": 0, "chest.pitch": 3, "chest.roll": 0,
            "head.turn": 0, "head.pitch": 4, "head.roll": 0,
            "tool.x": -0.17, "tool.y": -0.36, "tool.z": 0.65, "tool.az": -66, "tool.el": 16, "tool.edge": 75}),
    (0.36, {"hips.turn": -24, "hips.x": -0.035, "hips.y": 0.030, "hips.z": -0.045, "hips.pitch": -2,
            "spine.turn": -13, "chest.turn": -20, "chest.pitch": -4, "chest.roll": -5,
            "head.turn": -8, "head.pitch": 2, "head.roll": 5,
            "tool.x": -0.26, "tool.y": -0.27, "tool.z": 0.72, "tool.az": -104, "tool.el": 34, "tool.edge": 72}),
    (0.45, {"hips.turn": -27, "hips.x": -0.042, "hips.z": -0.055, "spine.turn": -15, "chest.turn": -23,
            "tool.az": -112, "tool.el": 37}),
    (HIT, {"hips.turn": 20, "hips.x": 0.022, "hips.y": -0.045, "hips.z": -0.070, "hips.pitch": 9,
           "spine.turn": 9, "chest.turn": 15, "chest.pitch": 7, "chest.roll": 2,
           "head.turn": 4, "head.pitch": 11, "head.roll": -4,
           "tool.x": -0.13, "tool.y": -0.40, "tool.z": 0.66, "tool.az": -56, "tool.el": 8, "tool.edge": 78}, "hit"),
    (0.65, {"chest.turn": 12, "head.pitch": 15, "tool.az": -62, "tool.el": 11, "hips.z": -0.062}),
    (0.72, {"hips.turn": 17, "hips.x": 0.020, "hips.y": -0.040, "chest.turn": 14, "head.pitch": 11,
            "tool.az": -58, "tool.el": 8}),
]

# The pickaxe and the hammer go up and down over the right shoulder. The settler leans to the left meanwhile, because
# straight above him the tool would cut through his big hat.
MINE = [
    (0.00, {"hips.turn": 2, "hips.y": 0.0, "hips.z": -0.035, "hips.pitch": 6, "spine.pitch": 4, "spine.turn": 1,
            "chest.pitch": 4, "chest.turn": 2, "chest.roll": -2, "head.pitch": 6, "head.turn": 0, "head.roll": 0,
            "tool.x": -0.19, "tool.y": -0.36, "tool.z": 0.70, "tool.az": -30, "tool.el": 52, "tool.edge": 0,
            "hold_L": 1, "palm_L.x": 0.16, "palm_L.y": -0.34, "palm_L.z": 0.64}),
    (0.12, {"hold_L": 0.35}),
    (0.18, {"chest.roll": 5, "head.roll": 5,
            "tool.x": -0.36, "tool.y": -0.23, "tool.z": 0.84, "tool.az": -38, "tool.el": 56, "tool.edge": 55}),
    (0.36, {"hips.turn": -14, "hips.y": 0.045, "hips.z": 0.0, "hips.pitch": -7, "spine.pitch": -8, "spine.turn": -7,
            "chest.pitch": -9, "chest.turn": -11, "chest.roll": 10, "head.pitch": -7, "head.turn": -3, "head.roll": 9,
            "tool.x": -0.43, "tool.y": -0.07, "tool.z": 0.97, "tool.az": -78, "tool.el": 47, "tool.edge": 105,
            "hold_L": 0, "palm_L.x": 0.31, "palm_L.y": -0.30, "palm_L.z": 0.82}),
    (0.46, {"hips.y": 0.052, "hips.z": 0.008, "spine.pitch": -10, "chest.pitch": -11, "chest.roll": 11, "head.roll": 10,
            "tool.z": 0.98, "tool.az": -94, "tool.el": 48, "tool.edge": 114, "hold_L": 0, "palm_L.z": 0.84}),
    (0.53, {"chest.roll": 9, "head.roll": 10,
            "tool.x": -0.39, "tool.y": -0.20, "tool.z": 0.91, "tool.az": -68, "tool.el": 52, "tool.edge": 62}),
    (HIT, {"hips.turn": 20, "hips.y": -0.030, "hips.z": -0.095, "hips.pitch": 13, "spine.pitch": 10, "spine.turn": 9,
           "chest.pitch": 10, "chest.turn": 15, "chest.roll": -2, "head.pitch": 18, "head.turn": 4, "head.roll": -2,
           "tool.x": -0.10, "tool.y": -0.39, "tool.z": 0.65, "tool.az": -52, "tool.el": 30, "tool.edge": 0,
           "hold_L": 1, "palm_L.x": 0.08, "palm_L.y": -0.36, "palm_L.z": 0.62}, "hit"),
    (0.65, {"tool.el": 37, "hips.z": -0.083, "head.pitch": 23}),
    (0.72, {"hips.y": -0.026, "hips.z": -0.090, "tool.el": 32, "head.pitch": 19, "hold_L": 1}),
]

GATHER = [
    (0.00, {"hips.y": 0.0, "hips.z": -0.02, "hips.pitch": 0, "spine.pitch": 0, "chest.pitch": -2, "chest.turn": 0,
            "head.pitch": 4, "head.roll": 0, "head.turn": 0,
            "palm_R.x": -0.13, "palm_R.y": -0.34, "palm_R.z": 0.70, "palm_L.x": 0.13, "palm_L.y": -0.34,
            "palm_L.z": 0.70, "fingers": 60}),
    (0.13, {"fingers": 0}),
    (0.36, {"hips.y": 0.120, "hips.z": -0.165, "hips.pitch": 34, "spine.pitch": 12, "chest.pitch": 10, "chest.turn": 8,
            "head.pitch": 30, "head.roll": 4,
            "palm_R.x": -0.17, "palm_R.y": -0.42, "palm_R.z": 0.50, "palm_L.x": 0.17, "palm_L.y": -0.40,
            "palm_L.z": 0.50, "fingers": 0}),
    (0.48, {"hips.z": -0.175, "hips.pitch": 36, "chest.turn": 5, "palm_R.x": -0.09, "palm_L.x": 0.09, "fingers": 60}),
    (0.76, {"hips.y": -0.015, "hips.z": 0.012, "hips.pitch": -6, "spine.pitch": -6, "chest.pitch": -8, "chest.turn": 0,
            "head.pitch": -5, "head.roll": 0,
            "palm_R.x": -0.12, "palm_R.y": -0.37, "palm_R.z": 0.83, "palm_L.x": 0.12, "palm_L.y": -0.37,
            "palm_L.z": 0.83, "fingers": 60}),
]

FISH_STANCE = {"foot_L.x": 0.045, "foot_L.y": 0.05, "foot_R.x": -0.035, "foot_R.y": -0.08, "foot_L.turn": 30,
               "foot_R.turn": 4}
FISH = [
    (0.00, {**FISH_STANCE, "hips.y": 0.010, "hips.z": -0.030, "hips.x": 0.0, "hips.pitch": 0, "hips.turn": 20,
            "spine.pitch": 2, "spine.turn": 6, "chest.pitch": 3, "chest.turn": 10, "head.pitch": 9, "head.turn": 4,
            "head.roll": 0,
            "tool.x": -0.13, "tool.y": -0.38, "tool.z": 0.62, "tool.az": -38, "tool.el": 26, "tool.edge": 0}),
    (0.30, {"hips.x": 0.012, "hips.z": -0.022, "tool.el": 30, "head.roll": 3, "chest.pitch": 1.5}),
    (0.52, {"hips.x": 0.0, "hips.y": -0.006, "hips.z": -0.050, "spine.pitch": 6, "chest.pitch": 7, "head.pitch": 14,
            "head.roll": 0, "tool.x": -0.12, "tool.y": -0.40, "tool.z": 0.60, "tool.el": 15}),
    (0.60, {"hips.y": 0.050, "hips.z": -0.040, "hips.pitch": -5, "spine.pitch": -6, "chest.pitch": -8, "head.pitch": 1,
            "tool.x": -0.24, "tool.y": -0.32, "tool.z": 0.74, "tool.az": -60, "tool.el": 62}),
    (0.68, {"tool.el": 56, "hips.y": 0.046}),
    (0.74, {"tool.el": 60, "tool.y": -0.325, "tool.z": 0.73, "hips.y": 0.046, "spine.pitch": -5, "chest.pitch": -6}),
]

BUILD = [
    (0.00, {"hips.y": 0.035, "hips.z": -0.070, "hips.pitch": 8, "hips.turn": -3, "spine.pitch": 5, "spine.turn": 0,
            "chest.pitch": 4, "chest.turn": -4, "chest.roll": 0, "head.pitch": 14, "head.turn": 6, "head.roll": 0,
            "tool.x": -0.25, "tool.y": -0.33, "tool.z": 0.76, "tool.az": 4, "tool.el": 48, "tool.edge": 0,
            "palm_L.x": 0.15, "palm_L.y": -0.38, "palm_L.z": 0.60}),
    (0.20, {"chest.roll": 4, "head.roll": 4,
            "tool.x": -0.39, "tool.y": -0.20, "tool.z": 0.86, "tool.az": -77, "tool.el": 69, "tool.edge": 100}),
    (0.38, {"hips.y": 0.045, "hips.z": -0.050, "hips.pitch": 4, "hips.turn": -10, "spine.pitch": 0, "spine.turn": -6,
            "chest.pitch": -2, "chest.turn": -13, "chest.roll": 7, "head.pitch": 10, "head.turn": 7, "head.roll": 6,
            "tool.x": -0.45, "tool.y": -0.13, "tool.z": 0.95, "tool.az": -110, "tool.el": 50, "tool.edge": 135,
            "palm_L.x": 0.16, "palm_L.y": -0.38, "palm_L.z": 0.60}),
    (0.47, {"hips.z": -0.047, "chest.roll": 7, "head.roll": 7,
            "tool.x": -0.44, "tool.z": 0.97, "tool.az": -117, "tool.el": 52, "tool.edge": 140}),
    (0.54, {"chest.roll": 5, "head.roll": 5,
            "tool.x": -0.40, "tool.y": -0.23, "tool.z": 0.90, "tool.az": -107, "tool.el": 66, "tool.edge": 117}),
    (HIT, {"hips.y": 0.005, "hips.z": -0.095, "hips.pitch": 11, "hips.turn": 6, "spine.pitch": 8, "spine.turn": 4,
           "chest.pitch": 7, "chest.turn": 8, "chest.roll": -3, "head.pitch": 18, "head.turn": 7, "head.roll": -3,
           "tool.x": -0.17, "tool.y": -0.38, "tool.z": 0.72, "tool.az": 2, "tool.el": 22, "tool.edge": 0,
           "palm_L.x": 0.16, "palm_L.y": -0.37, "palm_L.z": 0.61}, "hit"),
    (0.66, {"tool.el": 38, "tool.z": 0.75, "hips.z": -0.085, "head.pitch": 15}),
    (0.74, {"tool.el": 31, "tool.z": 0.74, "hips.z": -0.087}),
]


# --- blending the key poses --------------------------------------------------------------------------------

def tracks(keys):
    """Turns the table of poses into {channel: function of the share of the cycle}."""
    channels = {}
    for key in keys:
        for name, value in key[1].items():
            channels.setdefault(name, []).append((key[0], value, len(key) > 2))
    return {name: track(points) for name, points in channels.items()}


def track(points):
    """Loop through the points without overshoot. Slopes are zero at every turning point."""
    count = len(points)
    if count == 1:
        return lambda t: points[0][1]
    steps = [((points[(i + 1) % count][0] - points[i][0]) % 1 or 1) for i in range(count)]
    slopes = [(points[(i + 1) % count][1] - points[i][1]) / steps[i] for i in range(count)]
    arrive, leave = [], []
    for i in range(count):
        before, after = slopes[i - 1], slopes[i]
        smooth = 0 if before * after <= 0 else 2 * before * after / (before + after)
        arrive.append(before * 2.4 if points[i][2] else smooth)
        leave.append(0 if points[i][2] else smooth)

    def value(t):
        t = t % 1
        i = max((k for k in range(count) if points[k][0] <= t + 1e-9), default=count - 1)
        u = ((t - points[i][0]) % 1) / steps[i]
        a, b, step = points[i][1], points[(i + 1) % count][1], steps[i]
        return (a * (1 + 2 * u) * (1 - u) ** 2 + b * u * u * (3 - 2 * u)
                + leave[i] * step * u * (1 - u) ** 2 - arrive[(i + 1) % count] * step * u * u * (1 - u))
    return value


# --- posing --------------------------------------------------------------------------------------------------

def rotation(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 3, axis)


def angles(channels, name, share=1.0):
    get = lambda axis: channels.get(name + "." + axis, 0) * share
    return rotation(TURN, get("turn")) @ rotation(ROLL, get("roll")) @ rotation(PITCH, get("pitch"))


def between(a, b, share=1.0):
    """Smallest rotation from direction a to direction b, or only a share of it."""
    turn = a.normalized().rotation_difference(b.normalized())
    return Quaternion().slerp(turn, share).to_matrix()


def frame(edge, shaft):
    """Hand axes: fingers towards the edge, thumb along the shaft."""
    shaft = shaft.normalized()
    edge = (edge - shaft * edge.dot(shaft)).normalized()
    return Matrix((edge.cross(shaft), edge, shaft)).transposed()


class Pose:
    """One frame: rotations and moves of all bones in the model's directions, on top of the parent's pose."""

    def __init__(self, bones):
        self.bones = bones
        self.turns = {name: Matrix.Identity(3) for name in bones}
        self.moves = {name: Vector() for name in bones}
        self.placed = {}

    def place(self, *names):
        """Fixes the listed bones (parents first) and remembers how each one moved from its rest place."""
        for name in names:
            head, _, parent = self.bones[name][:3]
            above = self.placed[parent] if parent else Matrix.Identity(4)
            self.placed[name] = (above @ Matrix.Translation(head + self.moves[name])
                                 @ self.turns[name].to_4x4() @ Matrix.Translation(-head))

    def carried(self, name):
        return self.placed[name].to_3x3()

    def limb(self, upper, lower, target, pole):
        """Bends a two-bone limb so that its end lies at the target. Returns how many metres it is short."""
        start, middle = self.bones[upper][0], self.bones[lower][0]
        end = self.bones[lower][1]
        parent = self.bones[upper][2]
        a, b = (middle - start).length, (end - middle).length
        origin = self.placed[parent] @ start
        reach = target - origin
        distance = min(max(reach.length, abs(a - b) + 0.03), (a + b) * 0.9995)
        way = reach.normalized()
        along = (a * a - b * b + distance * distance) / (2 * distance)
        side = (pole - way * pole.dot(way)).normalized()
        joint = origin + way * along + side * math.sqrt(max(a * a - along * along, 0))
        tip = origin + way * distance
        self.turns[upper] = between(middle - start, self.carried(parent).inverted() @ (joint - origin))
        self.place(upper)
        self.turns[lower] = between(end - middle, self.carried(upper).inverted() @ (tip - joint))
        self.place(lower)
        return max(reach.length - distance, 0)

    def reach_shoulder(self, side, target):
        """Pushes the shoulder towards a target that is too far for the arm alone."""
        name = "Shoulder_" + side
        base, joint, parent = self.bones[name][:3]
        origin = self.placed[parent] @ base
        far = (target - self.placed[parent] @ joint).length
        need = min(max((far - 0.27) / 0.09, 0), 1)
        need = need * need * (3 - 2 * need)
        wanted = self.carried(parent).inverted() @ (target - origin)
        turn = between(joint - base, wanted)
        angle = turn.to_quaternion().angle
        self.turns[name] = between(joint - base, wanted, need * min(math.radians(32) / max(angle, 1e-6), 1))
        self.place(name)


def torso(pose, c):
    pose.place("Root")
    pose.moves["Hips"] = Vector((c.get("hips.x", 0), c.get("hips.y", 0), c.get("hips.z", 0)))
    pose.turns["Hips"] = angles(c, "hips")
    pose.turns["Spine"] = angles(c, "spine")
    pose.turns["Chest"] = angles(c, "chest")
    pose.moves["Chest"] = Vector((0, 0, c.get("chest.z", 0)))
    pose.place("Hips", "Spine", "Chest")
    # the head channels are absolute, so the settler keeps looking at the work while the body turns
    look = (pose.carried("Chest").inverted() @ angles(c, "head")).to_quaternion()
    pose.turns["Neck"] = Quaternion().slerp(look, 0.4).to_matrix()
    pose.turns["Head"] = Quaternion().slerp(look, 0.6).to_matrix()
    pose.place("Neck", "Head")


def leg(pose, side, ankle, foot):
    """Puts the ankle at a point and turns the boot. Returns how many metres the leg is short."""
    sign = 1 if side == "L" else -1
    short = pose.limb("UpperLeg_" + side, "LowerLeg_" + side, ankle, Vector((0.12 * sign, -1, 0.1)))
    pose.turns["Foot_" + side] = pose.carried("LowerLeg_" + side).inverted() @ foot
    pose.place("Foot_" + side)
    return short


def planted_legs(pose, c):
    short = 0
    for side in "LR":
        name = "foot_" + side
        ankle = pose.bones["Foot_" + side][0] + Vector([c[name + ".x"], c[name + ".y"], 0])
        short = max(short, leg(pose, side, ankle, angles(c, name)))
    return short


def fingers(pose, side, bend):
    pose.turns["Fingers_" + side] = rotation(ROLL, bend if side == "L" else -bend)


def swinging_arm(pose, c, side):
    """Arm posed by angles, for the clips with empty hands."""
    pose.place("Shoulder_" + side)
    for bone, name in (("UpperArm_", "arm_"), ("LowerArm_", "elbow_"), ("Hand_", "hand_")):
        pose.turns[bone + side] = angles(c, name + side)
        pose.place(bone + side)
    fingers(pose, side, c.get("fingers", 25))
    pose.place("Fingers_" + side)


POLES = {"R": Vector((-0.75, 0.45, -0.65)), "L": Vector((0.75, 0.45, -0.65))}


def reaching_arm(pose, c, side, hold=0.0, tool=None):
    """Arm that brings the palm to a point next to the chest or, with hold = 1, to the shaft of the tool."""
    chest = pose.placed["Chest"]
    shoulder = chest @ pose.bones["Shoulder_" + side][1]
    names = ["palm_%s.%s" % (side, axis) for axis in "xyz"]
    free = chest @ Vector([c[n] for n in names]) if names[0] in c else None
    if free:
        free = free - (free - shoulder).normalized() * 0.09
    wrist = free
    if hold > 0:
        point, shaft, edge = tool
        point = point + shaft * LEFT_HAND
        axes = frame((point - shoulder).normalized() + edge * 0.45, shaft)
        held = point - axes @ GRIP_L
        wrist = held if free is None else free.lerp(held, hold)
    pose.reach_shoulder(side, wrist)
    short = pose.limb("UpperArm_" + side, "LowerArm_" + side, wrist, pose.carried("Chest") @ POLES[side])
    if hold > 0:
        rest = pose.bones["Hand_" + side][3]
        turn = (pose.carried("LowerArm_" + side).inverted() @ axes @ rest.inverted()).to_quaternion()
        pose.turns["Hand_" + side] = Quaternion().slerp(turn, hold).to_matrix()
    pose.place("Hand_" + side)
    fingers(pose, side, c.get("fingers", 15 + (CLOSED - 15) * hold))
    pose.place("Fingers_" + side)
    return short * hold


def tool_arm(pose, c):
    """Right arm that holds the tool. Returns where the tool really is and how many metres the arm is short."""
    az, el, edge = (math.radians(c["tool." + n]) for n in ("az", "el", "edge"))
    shaft = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    left = Vector((math.cos(az), math.sin(az), 0))
    lift = Vector((-math.sin(az) * math.sin(el), math.cos(az) * math.sin(el), math.cos(el)))
    turn = pose.carried("Chest")
    shaft, blade = turn @ shaft, turn @ (left * math.sin(edge) - lift * math.cos(edge))
    point = pose.placed["Chest"] @ Vector((c["tool.x"], c["tool.y"], c["tool.z"]))
    axes = frame(blade, shaft)
    wrist = point - axes @ GRIP_R
    pose.reach_shoulder("R", wrist)
    short = pose.limb("UpperArm_R", "LowerArm_R", wrist, turn @ POLES["R"])
    rest = pose.bones["Hand_R"][3]
    pose.turns["Hand_R"] = pose.carried("LowerArm_R").inverted() @ axes @ rest.inverted()
    pose.place("Hand_R")
    fingers(pose, "R", CLOSED)
    pose.place("Fingers_R")
    return tool_in_hand(pose), short


def tool_in_hand(pose):
    """Grip point, direction of the shaft and direction of the blade, all from the pose of the right hand."""
    head, _, _, rest = pose.bones["Hand_R"]
    axes = pose.carried("Hand_R") @ rest
    return pose.placed["Hand_R"] @ head + axes @ GRIP_R, axes.col[2].copy(), axes.col[1].copy()


# --- clips ----------------------------------------------------------------------------------------------------

def idle(pose, c, t):
    lift = c["arms"]
    for side, sign in (("L", 1), ("R", -1)):
        c["arm_%s.roll" % side] = sign * (15 - 5 * lift)
        c["arm_%s.pitch" % side] = -4 - 3 * lift
        c["elbow_%s.pitch" % side] = -16 - 3 * lift
        c["elbow_%s.roll" % side] = sign * 6
    c["arm_L.roll"] -= 7        # keeps the glove off the satchel
    torso(pose, c)
    swinging_arm(pose, c, "L")
    swinging_arm(pose, c, "R")
    return planted_legs(pose, c)


def two_hands(pose, c, t):
    torso(pose, c)
    tool, short = tool_arm(pose, c)
    other = reaching_arm(pose, c, "L", c.get("hold_L", 1.0), tool)
    return max(short, other, planted_legs(pose, c))


def one_hand(pose, c, t):
    torso(pose, c)
    _, short = tool_arm(pose, c)
    reaching_arm(pose, c, "L")
    return max(short, planted_legs(pose, c))


def gather(pose, c, t):
    torso(pose, c)
    reaching_arm(pose, c, "L")
    reaching_arm(pose, c, "R")
    return planted_legs(pose, c)


STEP_SHARE = 0.25           # share of the cycle that one boot spends on the ground
TOE, HEEL = Vector((0, -0.186, -0.09)), Vector((0, 0.112, -0.09))      # ends of the sole, from the ankle


def boot_height(heel):
    """How high the ankle must be above its rest place for a tilted sole to just touch the ground."""
    tilt = rotation(PITCH, heel)
    return -min((tilt @ TOE).z, (tilt @ HEEL).z) - 0.09


def stride(t, cycle):
    """Boot of a run at WALK_SPEED: (ankle relative to its rest place, heel lift in degrees, on the ground).

    On the ground the boot moves back exactly as fast as the settler moves forward, first flat, then rolling
    over the toe. In the air it swings to the front.
    """
    travel = WALK_SPEED * cycle * STEP_SHARE
    front = -0.170
    if t < STEP_SHARE:
        u = t / STEP_SHARE
        heel = 46 * max((u - 0.35) / 0.65, 0) ** 1.5
        toe = Vector((0, front + TOE.y + travel * u, 0))
        return toe - rotation(PITCH, heel) @ TOE - Vector((0, 0, 0.09)), heel, True
    u = (t - STEP_SHARE) / (1 - STEP_SHARE)
    start, lifted, _ = stride(STEP_SHARE - 1e-6, cycle)
    ease = u * u * (3 - 2 * u)
    y = start.y + (front - start.y) * ease + 0.30 * u * (1 - u) ** 2 - 0.30 * u * u * (1 - u)
    heel = lifted * (1 - u) ** 1.5 + 24 * math.sin(math.pi * min(u * 1.35, 1)) - 18 * math.sin(math.pi * u ** 2.2)
    return Vector((0, y, boot_height(heel) + 0.075 * math.sin(math.pi * u))), heel, False


def walk(pose, c, t):
    swing = math.cos(math.tau * (t - 0.05))         # +1 when the left leg is in front
    bob = math.cos(2 * math.tau * (t - 0.115))      # +1 in the middle of each step on the ground
    late = math.cos(2 * math.tau * (t - 0.165))
    side = math.cos(math.tau * (t - 0.115))
    c.update({"hips.z": -0.040 - 0.030 * bob, "hips.x": 0.016 * side, "hips.y": 0.0, "hips.pitch": 5,
              "hips.turn": -13 * swing, "hips.roll": -3.5 * side, "spine.pitch": 5, "spine.turn": 9 * swing,
              "chest.pitch": 4 + 2 * bob, "chest.turn": 15 * swing, "chest.roll": 2.5 * side,
              "head.pitch": 4 + 3.0 * late, "head.turn": 3 * swing, "head.roll": 3.5 * side, "fingers": 62})
    for name, sign, ahead in (("L", 1, -swing), ("R", -1, swing)):
        c["arm_%s.roll" % name] = sign * (13 - 3 * ahead)
        c["arm_%s.pitch" % name] = -6 - 40 * ahead
        c["elbow_%s.pitch" % name] = -58 - 16 * ahead
        c["elbow_%s.roll" % name] = sign * (20 + 10 * ahead)
    c["arm_L.roll"] -= 8        # keeps the glove off the satchel
    torso(pose, c)
    swinging_arm(pose, c, "L")
    swinging_arm(pose, c, "R")
    short = 0
    for name, phase in (("L", t), ("R", t + 0.5)):
        ankle, heel, down = stride(phase % 1, CLIPS["Walk"][0])
        missing = leg(pose, name, pose.bones["Foot_" + name][0] + ankle + Vector((-0.02 if name == "L" else 0.02, 0, 0)),
                      rotation(PITCH, heel))
        short = max(short, missing if down else 0)
    return short


# name: (seconds, key poses, function that poses one frame, tool for the preview)
CLIPS = {
    "Idle": (6.0, IDLE, idle, None),
    "Walk": (0.5, [], walk, None),
    "Chop": (1.0, CHOP, two_hands, "axe"),
    "Mine": (1.0, MINE, two_hands, "pick"),
    "Gather": (1.0, GATHER, gather, None),
    "Fish": (3.0, FISH, two_hands, "rod"),
    "Build": (1.0, BUILD, one_hand, "hammer"),
}

# --- parts that swing on their own ------------------------------------------------------------------------------

# bone: (swings per second, damping, longest swing as a share of the bone, direction it cannot go)
SPRINGS = {
    "Pompom": (3.0, 0.22, 0.75, None),
    "Satchel": (2.4, 0.32, 0.36, Vector((-1, 0, 0))),
    "Pack": (4.2, 0.35, 0.22, Vector((0, -1, 0))),
}


def swing(poses, seconds):
    """Adds the delayed movement of the pompom, the satchel and the pack, as a loop."""
    count = len(poses)
    step = seconds / count
    parts = 8
    for name, (speed, damping, limit, wall) in SPRINGS.items():
        head, tail, parent, _ = poses[0].bones[name]
        length = (tail - head).length
        tips = [p.placed[parent] @ tail for p in poses]
        pull = [(tips[(i + 1) % count] - 2 * tips[i] + tips[i - 1]) / (step * step) for i in range(count)]
        omega = math.tau * speed
        offset, velocity = Vector(), Vector()
        result = [None] * count
        for loop in range(max(int(4 / seconds) + 1, 2)):
            for i in range(count):
                for _ in range(parts):
                    force = -pull[i] - velocity * (2 * damping * omega) - offset * (omega * omega)
                    velocity += force * (step / parts)
                    offset += velocity * (step / parts)
                result[i] = offset.copy()
        for pose, value in zip(poses, result):
            local = pose.carried(parent).inverted() @ value
            if wall:
                local -= wall * max(local.dot(wall), 0)
            size = local.length
            if size > 1e-9:
                local *= limit * length * math.tanh(size / (limit * length)) / size
            pose.turns[name] = between(tail - head, tail - head + local)
            pose.place(name)


# --- writing the clips ------------------------------------------------------------------------------------------

def skeleton(rig):
    """{bone: (head, tail, parent name, rest axes)}, parents first."""
    return {b.name: (b.head_local.copy(), b.tail_local.copy(), b.parent.name if b.parent else None,
                     b.matrix_local.to_3x3()) for b in rig.data.bones}


def solve(bones, name):
    """All frames of a clip without the closing one, and the largest distance a hand or boot was short."""
    seconds, keys, pose_frame, _ = CLIPS[name]
    channels = tracks(keys)
    count = round(seconds * FPS)
    poses, short = [], 0
    for i in range(count):
        t = i / count
        pose = Pose(bones)
        short = max(short, pose_frame(pose, {**STANCE, **{n: f(t) for n, f in channels.items()}}, t))
        poses.append(pose)
    swing(poses, seconds)
    return poses, short


def write(rig, name, poses):
    """Stores the frames as an action whose last frame repeats the first one."""
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create().action = action
    frames = list(range(len(poses) + 1))
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        rest = bone.bone.matrix_local.to_3x3()
        turns, moves = [], []
        for pose in poses + poses[:1]:
            turn = (rest.inverted() @ pose.turns[bone.name] @ rest).to_quaternion()
            if turns and turn.dot(turns[-1]) < 0:
                turn.negate()
            turns.append(turn)
            moves.append(rest.inverted() @ pose.moves[bone.name])
        for path, rows, size in (("rotation_quaternion", turns, 4), ("location", moves, 3)):
            for axis in range(size):
                curve = action.fcurve_ensure_for_datablock(rig, bone.path_from_id(path), index=axis)
                curve.keyframe_points.add(len(frames))
                curve.keyframe_points.foreach_set("co", [v for f in frames for v in (f, rows[f][axis])])
                for point in curve.keyframe_points:
                    point.interpolation = "LINEAR"
                curve.update()
    return action


def add_to(rig):
    """Creates all clips on the rig. Returns {name: (action, frames)} and leaves the rig in its rest pose."""
    bpy.context.scene.render.fps = FPS
    bones = skeleton(rig)
    result = {}
    for name in CLIPS:
        poses, short = solve(bones, name)
        result[name] = (write(rig, name, poses), poses)
        print("clip %-6s %3d frames, hands and boots miss their place by up to %.1f cm" % (name, len(poses), short * 100))
    # Unity shows the first animation of the file as the pose of the model, so the first one is a still rest pose
    write(rig, BIND_POSE, [Pose(bones)])
    rest(rig)
    return result


def rest(rig):
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.rotation_quaternion, bone.location = (1, 0, 0, 0), (0, 0, 0)

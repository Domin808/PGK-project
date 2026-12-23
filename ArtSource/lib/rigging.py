"""Posing helpers: rotations are given in the model's own directions instead of bone-local axes."""
from mathutils import Matrix, Vector

# Positive degrees: "pitch" leans an upright part forward and swings a hanging arm or leg back,
# "roll" tips an upright part to the character's left and raises a hanging right arm sideways,
# "turn" looks to the character's left.
AXES = {"pitch": Vector((1, 0, 0)), "roll": Vector((0, 1, 0)), "turn": Vector((0, 0, 1))}


def set_pose(rig, rotations, moves=None):
    """rotations: {bone: [("pitch", degrees), ...]} applied in order, on top of the parent's pose.

    moves: {bone: (x, y, z)} in metres. Bones that are not listed return to the rest pose.
    """
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        rest = bone.bone.matrix_local.to_3x3()
        total = Matrix.Identity(3)
        for axis, degrees in rotations.get(bone.name, ()):
            total = Matrix.Rotation(degrees * 0.017453292519943295, 3, AXES.get(axis, axis)) @ total
        bone.rotation_quaternion = (rest.inverted() @ total @ rest).to_quaternion()
        bone.location = rest.inverted() @ Vector((moves or {}).get(bone.name, (0, 0, 0)))

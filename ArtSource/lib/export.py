"""Command line and FBX export shared by all model scripts."""
import argparse
import os
import sys

import bpy


def arguments(description, **defaults):
    """Parses what follows `--` on the Blender command line."""
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument("--out", required=True, help="folder for the FBX file and its textures")
    parser.add_argument("--previews", help="folder for preview renders; skipped when missing")
    for name, (default, text) in defaults.items():
        parser.add_argument("--" + name.replace("_", "-"), type=type(default), default=default, help=text)
    values = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    result = parser.parse_args(values)
    result.out = os.path.abspath(result.out)
    os.makedirs(result.out, exist_ok=True)
    if result.previews:
        result.previews = os.path.abspath(result.previews)
        os.makedirs(result.previews, exist_ok=True)
    return result


def fbx(path, objects, animations=False):
    """Writes the objects for Unity: 1 unit = 1 m, up is +Y, a model facing -Y in Blender faces +Z.

    Materials keep only their names. Texture links are left out, because Blender would store the full
    path from this computer, and Unity assigns its own materials anyway.
    """
    for obj in bpy.context.view_layer.objects:
        obj.select_set(obj in objects)
    bpy.context.view_layer.objects.active = objects[0]
    materials = {m for obj in objects if obj.type == "MESH" for m in obj.data.materials if m and m.node_tree}
    images = [(node, node.image) for m in materials for node in m.node_tree.nodes if node.type == "TEX_IMAGE"]
    for node, _ in images:
        node.image = None
    try:
        bpy.ops.export_scene.fbx(
            filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH", "EMPTY"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            use_space_transform=True, bake_space_transform=False, mesh_smooth_type="OFF", use_triangles=True,
            use_mesh_modifiers=True, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
            use_armature_deform_only=False, bake_anim=animations, bake_anim_use_all_actions=animations,
            bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode="STRIP", embed_textures=False)
    finally:
        for node, image in images:
            node.image = image

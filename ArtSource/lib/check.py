"""Automatic checks of finished models, run together with the previews."""
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def posed(obj):
    """Vertices and faces of the object in its current pose."""
    view = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = view.to_mesh()
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    faces = [tuple(p.vertices) for p in mesh.polygons]
    view.to_mesh_clear()
    return points, faces


def back_faces(objects, views=60, grid=48, lowest=-0.05):
    """Share of the visible surface that shows its inner side, which the game would draw as a hole.

    Looks at the model from many directions around and above it, like the game camera could.
    """
    points, faces = [], []
    for obj in objects:
        p, f = posed(obj)
        faces += [tuple(i + len(points) for i in face) for face in f]
        points += p
    tree = BVHTree.FromPolygons(points, faces)
    center = sum(points, Vector()) / len(points)
    radius = max((p - center).length for p in points)
    seen = wrong = 0
    for k in range(views):
        up = lowest + (0.98 - lowest) * k / (views - 1)
        turn = k * 2.399963
        out = Vector((np.cos(turn) * np.sqrt(1 - up * up), np.sin(turn) * np.sqrt(1 - up * up), up))
        side = out.cross(Vector((0, 0, 1))).normalized()
        top = side.cross(out)
        for a in np.linspace(-radius, radius, grid):
            for b in np.linspace(-radius, radius, grid):
                hit = tree.ray_cast(center + out * radius * 3 + side * a + top * b, -out)
                if hit[0] is not None:
                    seen += 1
                    wrong += hit[1].dot(out) < -1e-4
    return wrong / max(seen, 1)


def stretch(obj):
    """How many times the most stretched edge of at least 1 cm is longer than in the rest pose."""
    rest = np.array([obj.matrix_world @ v.co for v in obj.data.vertices])
    now = np.array(posed(obj)[0])
    edges = np.array([e.vertices[:] for e in obj.data.edges])
    before = np.linalg.norm(rest[edges[:, 0]] - rest[edges[:, 1]], axis=1)
    after = np.linalg.norm(now[edges[:, 0]] - now[edges[:, 1]], axis=1)
    long = before > 0.01
    return float((after[long] / before[long]).max())

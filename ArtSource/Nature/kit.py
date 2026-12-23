"""Shapes and assembly for static models that share one palette material.

It adds to lib/geometry.py what plants, rocks and wooden things need: puffs, limbs, faceted rocks and
rounded boards. Nature, props, buildings and tools can all use it:

    from Nature import kit

Everything returns pieces. `model` joins pieces into one object and `export_static` writes the FBX.
Blender axes: Z is up, the front of a model faces -Y. Colours are names from lib/palette.py.
"""
import bmesh
import bpy
import numpy as np
from mathutils import Matrix

from lib import geometry as geo, palette
from lib.geometry import Part, TAU, unit

MATERIAL = "M_Palette"
FLAT = "Flat"          # vertex group of faceted pieces, which get flat faces with soft edges


class Solid:
    """Piece made of flat faces with bevelled edges, unlike the grids in lib/geometry.py."""

    def __init__(self, vertices, faces, colors):
        self.vertices, self.faces, self.colors = np.asarray(vertices, dtype=float), faces, colors

    def moved(self, matrix=None, offset=(0, 0, 0)):
        if matrix is not None:
            self.vertices = self.vertices @ np.asarray(matrix, dtype=float).T
        self.vertices = self.vertices + np.asarray(offset, dtype=float)
        return self

    def facing_out(self):
        """Turns the faces so that the front of the closed shape is outside."""
        volume = 0.0
        for face in self.faces:
            p = self.vertices[face]
            volume += sum(np.dot(p[0], np.cross(p[i], p[i + 1])) for i in range(1, len(p) - 1))
        if volume < 0:
            self.faces = [face[::-1] for face in self.faces]
        return self

    def build(self, material):
        mesh = bpy.data.meshes.new("Solid")
        mesh.from_pydata([tuple(v) for v in self.vertices], [], self.faces)
        uvs = [palette.uv(color) for face, color in zip(self.faces, self.colors) for _ in face]
        mesh.uv_layers.new(name="UVMap").uv.foreach_set("vector", np.array(uvs, dtype=np.float32).ravel())
        mesh.polygons.foreach_set("use_smooth", np.ones(len(self.faces), dtype=bool))
        mesh.materials.append(material)
        obj = bpy.data.objects.new("Solid", mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.vertex_groups.new(name=FLAT).add(range(len(self.vertices)), 1.0, "REPLACE")
        return obj


# --- soft shapes -----------------------------------------------------------------------------------

def puff(center, radii, color, rows=6, columns=8, lumps=0.0, seed=0, floor=None, axis=(0, 0, 1)):
    """Slightly uneven ball. floor: height below which the shape is cut flat and widened a little."""
    radii = np.broadcast_to(np.asarray(radii, dtype=float), 3)
    random = np.random.default_rng(seed)
    turn = random.uniform(0, TAU)
    waves = random.normal(size=(5, 3)) * 2.2
    shift = random.uniform(0, TAU, 5)
    grid = []
    for t in np.linspace(0, np.pi, rows):
        a = turn + np.arange(columns) / columns * TAU
        d = np.stack([np.sin(t) * np.cos(a), np.sin(t) * np.sin(a), np.full(columns, -np.cos(t))], axis=1)
        grid.append(d * (1 + lumps * np.sin(d @ waves.T + shift).sum(axis=1, keepdims=True) / 2.2))
    grid = np.array(grid) @ basis(axis).T * radii + np.asarray(center, dtype=float)
    if floor is not None:
        grid[..., 2] = np.maximum(grid[..., 2], floor)
    return Part("puff", grid, color=color)


def basis(axis):
    """Rotation matrix that turns the Z axis into the given direction."""
    z = unit(axis)
    x = unit(np.cross((0, 1, 0) if abs(z[1]) < 0.9 else (1, 0, 0), z))
    return np.stack([x, np.cross(z, x), z], axis=1)


def limb(points, radii, color, columns=6, rows=6, flat=1.0, tip=True, foot=False):
    """Tapering branch, trunk, rope or stem through the given points. radii: one per point.

    tip, foot: whether the last and the first end are closed. Leave open only what is hidden.
    """
    line = geo.path(points, rows)
    length = np.linspace(0, 1, len(radii))
    width = geo.curve(np.stack([length, radii], axis=1), np.linspace(0, 1, rows))
    direction = unit(np.asarray(points[-1], dtype=float) - np.asarray(points[0], dtype=float))
    grid = geo.tube(line, basis(direction)[:, 0], width, width * flat, columns)
    if tip:      # rounded end
        ahead = unit(line[-1] - line[-2]) * width[-1] * 0.8
        grid = np.concatenate([grid, np.broadcast_to(line[-1] + ahead, (1, columns, 3))])
    if foot:
        behind = unit(line[0] - line[1]) * width[0] * 0.5
        grid = np.concatenate([np.broadcast_to(line[0] + behind, (1, columns, 3)), grid])
    return Part("limb", grid, color=color)


def lathe(profile, color, columns=12, center=(0, 0, 0), axis=(0, 0, 1), wave=None):
    """Turned shape. profile: [(radius, height), ...] from bottom to top, radius 0 closes the end.

    wave: optional function (row, angles) returning (radius multiplier, height offset) for each column.
    """
    a = np.arange(columns) / columns * TAU
    rows = []
    for k, (r, z) in enumerate(profile):
        scale, rise = wave(k, a) if wave and r > 0 else (np.ones(columns), np.zeros(columns))
        rows.append(np.stack([np.cos(a) * r * scale, np.sin(a) * r * scale, z + rise], axis=1))
    return Part("lathe", np.array(rows) @ basis(axis).T + np.asarray(center, dtype=float), color=color)


def leaf(root, tip, width, color, droop=0.0, rows=5, thickness=0.35):
    """Thick blade of grass or leaf: three sides, widest near the root, closed point at the tip."""
    root, tip = np.asarray(root, dtype=float), np.asarray(tip, dtype=float)
    t = np.linspace(0, 1, rows)
    line = root + (tip - root) * t[:, None]
    line[:, 2] += (np.sin(t * np.pi * 0.72) * 0.9 - t * 0.7) * droop
    side = unit(np.cross(tip - root, (0, 0, 1)) + [1e-6, 0, 0])
    up = unit(np.cross(side, tip - root))
    half = width / 2 * np.array([0.7 + 0.6 * x if x < 0.4 else 0.94 * (1 - ((x - 0.4) / 0.6) ** 2) for x in t])[:, None]
    half[-1] = 0
    grid = np.stack([line - side * half, line + up * half * 2 * thickness, line + side * half], axis=1)
    return Part("leaf", np.concatenate([grid, (line - up * half * thickness * 0.6)[:, None]], axis=1), color=color)


# --- faceted shapes --------------------------------------------------------------------------------

def _finish(bm, bevel, color, edge_color, shade):
    """Bevels all edges and gives every face a colour."""
    edges = set()
    if bevel:
        made = bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, profile=0.5,
                               affect="EDGES", clamp_overlap=True)
        edges = set(made["faces"])
    bm.normal_update()
    bm.verts.index_update()
    colors = []
    for face in bm.faces:
        chosen = edge_color if edge_color and face in edges and face.normal.z > 0.15 else color
        colors.append(shade(np.array(face.normal), np.array(face.calc_center_median()), face in edges) or chosen
                      if shade else chosen)
    solid = Solid([v.co[:] for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces], colors)
    bm.free()
    return solid


def cut_solid(bm, planes):
    """Keeps the part of a convex solid that lies behind every plane (point, normal)."""
    for point, normal in planes:
        cut = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                                     plane_co=point, plane_no=normal, clear_outer=True)
        edges = [e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
        if len(edges) > 2:
            bmesh.ops.contextual_create(bm, geom=edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])


def rock(size, seed, color="stone", edge_color="stone_light", cuts=9, bevel=0.05, floor=-0.08, slices=(),
         shade=None):
    """Chunky boulder standing on the ground. size: full width, depth and height.

    slices: extra planes (point, normal), for example to split one boulder in two.
    shade: optional function (normal, center, is_edge) that picks the colour of a face.
    """
    random = np.random.default_rng(seed)
    half = np.array(size, dtype=float) / 2
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2)
    planes = []
    corners = [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    for k in range(cuts):
        base = np.array(corners[k % 8]) if k < 8 else random.normal(size=3)
        if k < 8 and base[2] < 0:
            base = base * [1, 1, 0.45]
        normal = unit(base + random.normal(size=3) * 0.42)
        planes.append((normal * random.uniform(0.92, 1.12), normal))
    cut_solid(bm, planes)
    for v in bm.verts:
        v.co = [v.co.x * half[0], v.co.y * half[1], v.co.z * half[2] + half[2] + floor]
    cut_solid(bm, slices)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=bevel * 0.9)
    bmesh.ops.dissolve_limit(bm, angle_limit=0.12, verts=bm.verts[:], edges=bm.edges[:])
    solid = _finish(bm, bevel, color, edge_color, shade)
    return without_faces(solid, lambda c, n: c[2] < floor * 0.4 and n[2] < -0.7)


def without_faces(solid, unwanted):
    """Drops faces nobody can see, such as the underside. unwanted(center, normal) -> bool."""
    kept = []
    for face, color in zip(solid.faces, solid.colors):
        p = solid.vertices[face]
        normal = unit(np.cross(p, np.roll(p, -1, axis=0)).sum(axis=0))
        if not unwanted(p.mean(axis=0), normal):
            kept.append((face, color))
    used = sorted({i for face, _ in kept for i in face})
    renumber = {old: new for new, old in enumerate(used)}
    return Solid(solid.vertices[used], [[renumber[i] for i in f] for f, _ in kept], [c for _, c in kept])


def board(size, color, bevel=0.02, end_color=None, edge_color=None, taper=(1, 1)):
    """Box with rounded edges, centred at zero, with its length along X.

    end_color: colour of the two cut ends. taper: width and height of the +X end compared with the other one.
    """
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        end = v.co.x > 0
        v.co = [v.co.x * size[0], v.co.y * size[1] * (taper[0] if end else 1), v.co.z * size[2] * (taper[1] if end else 1)]
    shade = (lambda n, c, is_edge: end_color if abs(n[0]) > 0.75 and not is_edge else None) if end_color else None
    return _finish(bm, bevel, color, edge_color, shade)


def prism(outline, length, colors, bevel=0.015, center=0.0):
    """Outline drawn in the YZ plane and pulled along X, for example an arched lid.

    colors: one colour for each side, starting with the side between the first two points, then one for both ends.
    """
    n = len(outline)
    vertices = [(center + side * length / 2, y, z) for side in (-1, 1) for y, z in outline]
    faces = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n))[::-1], list(range(n, 2 * n))]
    bm = bmesh.new()
    points = [bm.verts.new(v) for v in vertices]
    layer = bm.faces.layers.int.new("color")
    for k, face in enumerate(faces):
        bm.faces.new([points[i] for i in face])[layer] = min(k, n)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel:      # only the rims, the long edges stay crisp like joints between boards
        rims = [e for e in bm.edges if e.verts[0].co.x == e.verts[1].co.x]
        bmesh.ops.bevel(bm, geom=rims, offset=bevel, segments=1, profile=0.5, affect="EDGES", clamp_overlap=True)
    bm.verts.index_update()
    solid = Solid([v.co[:] for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces],
                  [colors[f[layer]] for f in bm.faces])
    bm.free()
    return solid


def plank(points, up, width, thickness, color, end_color=None, tear=0.0):
    """Bent board along a line, with a rectangular section. up: direction out of its wide side, one per point.

    width, thickness: one value or one per point. end_color: colour of the first, broken end.
    tear: how much further one side of that end reaches, in metres.
    """
    points = np.asarray(points, dtype=float)
    n = len(points)
    along = unit(np.gradient(points, axis=0))
    up = unit(np.broadcast_to(np.asarray(up, dtype=float), (n, 3)))
    side = unit(np.cross(along, up))
    up = np.cross(side, along)
    w = np.broadcast_to(width, n)[:, None] / 2
    t = np.broadcast_to(thickness, n)[:, None] / 2
    grid = np.stack([points - side * w - up * t, points + side * w - up * t, points + side * w + up * t,
                     points - side * w + up * t], axis=1)
    if tear:      # broken diagonally
        grid[0, [1, 2]] -= along[0] * tear
    faces, colors = [], []
    for r in range(n - 1):
        for c in range(4):
            faces.append([r * 4 + c, r * 4 + (c + 1) % 4, r * 4 + 4 + (c + 1) % 4, r * 4 + 4 + c])
            colors.append(color)
    faces += [[3, 2, 1, 0], [n * 4 - 4 + c for c in range(4)]]
    colors += [end_color or color, color]
    solid = Solid(grid.reshape(-1, 3), faces, colors)
    return solid.facing_out()


# --- assembly --------------------------------------------------------------------------------------

def model(name, pieces, material, pivot=(0, 0, 0), parent=None):
    """Joins pieces into one object. pivot: the point, in model space, that becomes its zero."""
    parts = [p for p in pieces if isinstance(p, Part)]
    objects = [piece.build(material) for piece in pieces if isinstance(piece, Solid)]
    if parts:
        soft = geo.build(name, parts, material)
        soft.data.attributes.remove(soft.data.attributes["mirrored"])
        objects.append(soft)
    obj = objects[-1]
    if len(objects) > 1:
        with bpy.context.temp_override(active_object=obj, object=obj, selected_editable_objects=objects,
                                       selected_objects=objects):
            bpy.ops.object.join()
    if FLAT in obj.vertex_groups:
        weighted = obj.modifiers.new("Normals", "WEIGHTED_NORMAL")
        weighted.vertex_group, weighted.weight = FLAT, 60
        mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        obj.modifiers.clear()
        old, obj.data = obj.data, mesh
        bpy.data.meshes.remove(old)
    obj.vertex_groups.clear()
    obj.name = obj.data.name = name
    pivot = np.asarray(pivot, dtype=float)
    obj.data.transform(Matrix.Translation(-pivot))
    obj.location = pivot
    if parent:
        obj.parent = parent
    bpy.context.view_layer.update()
    return obj


def export_static(path, objects):
    """FBX for models without a skeleton: every object keeps zero rotation and scale 1 in Unity.

    Thanks to that a prefab can be placed with any rotation and still stands upright.
    """
    for obj in bpy.context.view_layer.objects:
        obj.select_set(obj in objects)
    bpy.context.view_layer.objects.active = objects[0]
    materials = {m for obj in objects if obj.type == "MESH" for m in obj.data.materials if m and m.node_tree}
    images = [(node, node.image) for m in materials for node in m.node_tree.nodes if node.type == "TEX_IMAGE"]
    for node, _ in images:      # otherwise the file would remember the folder of the preview texture
        node.image = None
    try:
        bpy.ops.export_scene.fbx(
            filepath=str(path), use_selection=True, object_types={"MESH", "EMPTY"}, apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_space_transform=True,
            bake_space_transform=True, mesh_smooth_type="OFF", use_triangles=True, use_mesh_modifiers=True,
            bake_anim=False, path_mode="STRIP", embed_textures=False)
    finally:
        for node, image in images:
            node.image = image


def size(objects):
    """Width, depth and height of the model in metres, and its triangle count."""
    points = np.array([(o.matrix_world @ v.co)[:] for o in objects for v in o.data.vertices])
    low, high = points.min(axis=0), points.max(axis=0)
    return (*(high - low), high[2]), sum(geo.triangle_count(o) for o in objects)

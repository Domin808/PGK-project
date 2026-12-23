"""Builds soft, rounded meshes from regular grids of points.

A Part is a grid: rows run along the shape, columns run around it. The same grid gives the faces,
the UVs, the bone weights and the 3D positions used to paint textures.
Blender axes: Z is up, the model faces -Y, so its left side is +X.
"""
import bpy
import numpy as np

TAU = 2 * np.pi


class Part:
    def __init__(self, name, grid, closed=True, weights="Root", texture=None, color=None):
        """closed: the last column joins the first one. A row whose points all coincide becomes one vertex.

        texture: name of the area in a painted texture atlas. color: name of a flat palette colour,
        or a list with one name for every band between two rows, from the first row up.
        """
        self.name = name
        self.grid = np.asarray(grid, dtype=np.float64)
        self.closed = closed
        self.weights = weights
        self.texture = texture or name
        self.color = color
        self.mirrored = False

    @property
    def rows(self):
        return self.grid.shape[0]

    @property
    def columns(self):
        return self.grid.shape[1]

    def is_pole(self, row):
        return np.ptp(self.grid[row], axis=0).max() < 1e-7

    def row_v(self):
        """V coordinate of every row, proportional to the distance along the shape."""
        step = np.linalg.norm(np.diff(self.grid, axis=0), axis=2).mean(axis=1)
        v = np.concatenate([[0], np.cumsum(np.maximum(step, 1e-6))])
        return v / v[-1]

    def moved(self, matrix=None, offset=(0, 0, 0)):
        matrix = np.eye(3) if matrix is None else matrix
        self.grid = self.grid @ np.asarray(matrix).T + np.asarray(offset)
        return self


def mirrored(part):
    """The same part on the other side of the body. It shares the texture area with the original."""
    other = Part(part.name.replace("_L", "_R"), part.grid * [-1, 1, 1], part.closed, None, part.texture, part.color)
    other.mirrored = True
    source = part.weights
    if isinstance(source, str):
        other.weights = swap_side(source)
    else:
        other.weights = lambda p: {swap_side(b): w for b, w in source(p * [-1, 1, 1]).items()}
    return other


def swap_side(name):
    if name.endswith("_L"):
        return name[:-2] + "_R"
    if name.endswith("_R"):
        return name[:-2] + "_L"
    return name


# --- curves -------------------------------------------------------------------------------------

def smoothstep(low, high, x):
    t = np.clip((np.asarray(x, dtype=float) - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def curve(keys, t):
    """Smooth interpolation through keys [(position, value, ...), ...] without overshooting."""
    keys = np.asarray(keys, dtype=float)
    x, y = keys[:, 0], keys[:, 1:]
    t = np.clip(np.atleast_1d(np.asarray(t, dtype=float)), x[0], x[-1])
    h = np.diff(x)[:, None]
    d = np.diff(y, axis=0) / h
    m = np.zeros_like(y)
    if len(x) > 2:
        same = d[:-1] * d[1:] > 0
        with np.errstate(divide="ignore", invalid="ignore"):
            w1, w2 = 2 * h[1:] + h[:-1], h[1:] + 2 * h[:-1]
            m[1:-1] = np.where(same, (w1 + w2) / (w1 / d[:-1] + w2 / d[1:]), 0)
    m[0], m[-1] = d[0], d[-1]
    i = np.clip(np.searchsorted(x, t, side="right") - 1, 0, len(x) - 2)
    s = ((t - x[i]) / h[i, 0])[:, None]
    result = ((1 + 2 * s) * (1 - s) ** 2 * y[i] + s * (1 - s) ** 2 * h[i] * m[i]
              + s * s * (3 - 2 * s) * y[i + 1] + s * s * (s - 1) * h[i] * m[i + 1])
    return result[:, 0] if y.shape[1] == 1 else result


def path(points, count):
    """Evenly spaced points on a smooth line through the given points."""
    points = np.asarray(points, dtype=float)
    length = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1))])
    # Catmull-Rom tangents keep the line rounded also where it turns back
    tangent = np.gradient(points, length, axis=0)
    fine = np.linspace(0, length[-1], count * 12)
    i = np.clip(np.searchsorted(length, fine, side="right") - 1, 0, len(points) - 2)
    h = (length[i + 1] - length[i])[:, None]
    s = (fine - length[i])[:, None] / h
    dense = ((1 + 2 * s) * (1 - s) ** 2 * points[i] + s * (1 - s) ** 2 * h * tangent[i]
             + s * s * (3 - 2 * s) * points[i + 1] + s * s * (s - 1) * h * tangent[i + 1])
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(dense, axis=0), axis=1))])
    even = np.linspace(0, along[-1], count)
    return np.stack([np.interp(even, along, dense[:, k]) for k in range(3)], axis=1)


def unit(v):
    v = np.asarray(v, dtype=float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def ring(columns, exponent=2.0, start=0.0):
    """Rounded outline (cos, sin). Exponent 2 is an ellipse, more is closer to a rounded box."""
    a = start + np.arange(columns) / columns * TAU
    c, s = np.cos(a), np.sin(a)
    return np.sign(c) * np.abs(c) ** (2 / exponent), np.sign(s) * np.abs(s) ** (2 / exponent)


# --- shapes -------------------------------------------------------------------------------------

def loft(centers, axis_a, axis_b, radius_a, radius_b, columns, exponent=2.0, start=0.0):
    """Skin over a row of rings. Axes and radii may be constant or given per ring."""
    centers = np.asarray(centers, dtype=float)
    n = len(centers)
    axis_a, axis_b = np.broadcast_to(axis_a, (n, 3)), np.broadcast_to(axis_b, (n, 3))
    radius_a, radius_b = np.broadcast_to(radius_a, n), np.broadcast_to(radius_b, n)
    exponent = np.broadcast_to(exponent, n)
    rows = []
    for k in range(n):
        c, s = ring(columns, exponent[k], start)
        rows.append(centers[k] + np.outer(c * radius_a[k], axis_a[k]) + np.outer(s * radius_b[k], axis_b[k]))
    return np.array(rows)


def tube(points, normals, half_width, half_height, columns, exponent=2.0, start=0.0, lift=0.0):
    """Tube along a line. Width lies in the surface the line runs on, height points along its normal."""
    points, n = np.asarray(points, dtype=float), len(points)
    tangent = unit(np.gradient(points, axis=0))
    normals = np.broadcast_to(np.asarray(normals, dtype=float), (n, 3))
    side = unit(np.cross(tangent, normals))
    normals = unit(np.cross(side, tangent))
    lift = np.broadcast_to(lift, n)[:, None]
    return loft(points + normals * lift, side, normals, half_width, half_height, columns, exponent, start)


def ribbon(points, normals, half_width, thickness, lift=0.0):
    """Flat strap without the underside: four columns, softly rounded edges."""
    points = np.asarray(points, dtype=float)
    tangent = unit(np.gradient(points, axis=0))
    normals = np.broadcast_to(np.asarray(normals, dtype=float), points.shape)
    side = unit(np.cross(tangent, normals))
    normals = unit(np.cross(side, tangent))
    half_width = np.broadcast_to(half_width, len(points))[:, None]
    lift = np.broadcast_to(lift, len(points))[:, None]
    base = points + normals * lift
    low = normals * thickness * 0.4
    top = normals * thickness
    return np.stack([base - side * half_width - low, base - side * half_width * 0.84 + top,
                     base + side * half_width * 0.84 + top, base + side * half_width - low], axis=1)


def round_ends(count, share=0.5):
    """Radius multipliers for a tube whose both ends close softly. First and last value is zero."""
    t = np.linspace(-1, 1, count)
    edge = np.clip((np.abs(t) - (1 - share)) / share, 0, 1)
    return np.sqrt(np.maximum(1 - edge ** 2, 0))


def tilt(axis, degrees):
    """Rotation matrix around an axis."""
    x, y, z = unit(axis)
    a = np.radians(degrees)
    c, s, k = np.cos(a), np.sin(a), 1 - np.cos(a)
    return np.array([[c + x * x * k, x * y * k - z * s, x * z * k + y * s],
                     [y * x * k + z * s, c + y * y * k, y * z * k - x * s],
                     [z * x * k - y * s, z * y * k + x * s, c + z * z * k]])


# --- meshes -------------------------------------------------------------------------------------

def build(name, parts, material=None, areas=None):
    """Joins parts into one mesh object with UVs, smooth shading and vertex groups.

    areas: {texture: (u0, v0, u1, v1)} from an atlas. Without it every part takes its palette colour.
    """
    from . import palette
    vertices, faces, uvs, is_mirrored, groups = [], [], [], [], {}
    for part in parts:
        rows, columns = part.rows, part.columns
        index = np.zeros((rows, columns), dtype=int)
        first = len(vertices)
        for r in range(rows):
            if part.is_pole(r):
                index[r] = len(vertices)
                vertices.append(part.grid[r, 0])
            else:
                index[r] = np.arange(columns) + len(vertices)
                vertices.extend(part.grid[r])
        v = part.row_v()
        spans = columns if part.closed else columns - 1
        if areas:
            u0, v0, u1, v1 = areas[part.texture]
        def corner(r, c):
            return u0 + (u1 - u0) * c / spans, v0 + (v1 - v0) * v[r]
        flip = faces_inward(part)
        for r in range(rows - 1):
            if not areas:
                u0, v0 = u1, v1 = palette.uv(part.color if isinstance(part.color, str) else part.color[r])
            for c in range(spans):
                d = (c + 1) % columns
                quad = [(index[r, c], corner(r, c)), (index[r, d], corner(r, c + 1)),
                        (index[r + 1, d], corner(r + 1, c + 1)), (index[r + 1, c], corner(r + 1, c))]
                if part.is_pole(r):
                    quad = [(index[r, c], corner(r, c + 0.5)), quad[2], quad[3]]
                elif part.is_pole(r + 1):
                    quad = [quad[0], quad[1], (index[r + 1, c], corner(r + 1, c + 0.5))]
                if flip:
                    quad.reverse()
                faces.append([q[0] for q in quad])
                uvs.extend(q[1] for q in quad)
                is_mirrored.append(part.mirrored)
        points = np.array(vertices[first:])
        weights = {part.weights: np.ones(len(points))} if isinstance(part.weights, str) else part.weights(points)
        for bone, w in weights.items():
            groups.setdefault(bone, []).append((first, np.broadcast_to(w, len(points))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(p) for p in vertices], [], faces)
    mesh.uv_layers.new(name="UVMap").uv.foreach_set("vector", np.array(uvs, dtype=np.float32).ravel())
    mesh.attributes.new("mirrored", "BOOLEAN", "FACE").data.foreach_set("value", np.array(is_mirrored))
    mesh.polygons.foreach_set("use_smooth", np.ones(len(faces), dtype=bool))
    mesh.update()
    if material:
        mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for bone, chunks in groups.items():
        group = obj.vertex_groups.new(name=bone)
        for first, w in chunks:
            for i, value in enumerate(w):
                if value > 1e-3:
                    group.add([first + i], float(value), "REPLACE")
    return obj


def faces_inward(part):
    """True when the natural winding of the grid points into the shape."""
    g = np.concatenate([part.grid, part.grid[:, :1]], axis=1) if part.closed else part.grid
    normal = np.cross(g[1:, 1:] - g[:-1, :-1], g[1:, :-1] - g[:-1, 1:])
    middle = (g[1:, 1:] + g[:-1, :-1] + g[1:, :-1] + g[:-1, 1:]) / 4
    if getattr(part, "outside", None) is not None:
        return float((normal * np.asarray(part.outside)).sum()) < 0
    if part.closed and part.is_pole(0) and part.is_pole(part.rows - 1):
        return float((normal * (middle - part.grid.mean(axis=(0, 1)))).sum()) < 0      # sign of the volume
    rings = part.grid.mean(axis=1)
    inside = ((rings[1:] + rings[:-1]) / 2)[:, None]
    ends = part.grid.mean(axis=(0, 1))
    return float((normal * (middle - inside)).sum() + 0.2 * (normal * (middle - ends)).sum()) < 0


def triangle_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)

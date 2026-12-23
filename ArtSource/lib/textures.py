"""Paints one texture atlas for a model straight from its geometry.

Every texture area is a function of the 3D position on the surface, so patterns have no seams and
keep their real size in metres. The painter returns colour and height, and the normal map is derived
from the height.
"""
import bpy
import numpy as np

from . import palette

PADDING = 6


class Surface:
    """What a painter sees: arrays of the area's size, first row at V = 0."""

    def __init__(self, part, width, height):
        self.width, self.height = width, height
        self.u = np.broadcast_to((np.arange(width) + 0.5) / width, (height, width)).astype(np.float32)
        self.v = np.broadcast_to(((np.arange(height) + 0.5) / height)[:, None], (height, width)).astype(np.float32)
        grid = np.concatenate([part.grid, part.grid[:, :1]], axis=1) if part.closed else part.grid
        self.closed = part.closed
        x = self.u[0] * (grid.shape[1] - 1)
        i = np.minimum(x.astype(int), grid.shape[1] - 2)
        t = (x - i)[None, :, None]
        wide = grid[:, i] * (1 - t) + grid[:, i + 1] * t
        row_v = part.row_v()
        j = np.clip(np.searchsorted(row_v, self.v[:, 0], side="right") - 1, 0, len(row_v) - 2)
        s = ((self.v[:, 0] - row_v[j]) / (row_v[j + 1] - row_v[j]))[:, None, None]
        self.p = (wide[j] * (1 - s) + wide[j + 1] * s).astype(np.float32)
        self.x, self.y, self.z = self.p[..., 0], self.p[..., 1], self.p[..., 2]
        step = np.linalg.norm(np.diff(part.grid, axis=0), axis=2).mean(axis=1).sum()
        self.along = self.v * step                       # metres from the first row
        self.pixel_u = self._pixel_size(1)
        self.pixel_v = self._pixel_size(0)

    def _pixel_size(self, axis):
        size = np.linalg.norm(self.slope(self.p, axis), axis=2)
        return np.maximum(size, np.median(size) * 0.35)

    def slope(self, values, axis):
        if axis == 1 and self.closed:
            return (np.roll(values, -1, 1) - np.roll(values, 1, 1)) / 2
        return np.gradient(values, axis=axis)

    def normal_map(self, height):
        nx = -self.slope(height, 1) / self.pixel_u
        ny = -self.slope(height, 0) / self.pixel_v
        n = np.stack([nx, ny, np.ones_like(nx)], axis=2)
        return n / np.linalg.norm(n, axis=2, keepdims=True)


class Paint:
    """Result of a painter. Colour is sRGB, height is in metres."""

    def __init__(self, color, height=None, smoothness=0.15, metallic=0.0):
        self.color, self.height, self.smoothness, self.metallic = color, height, smoothness, metallic


# --- noise --------------------------------------------------------------------------------------

def _hash(ix, iy, iz, seed):
    h = (ix.astype(np.uint32) * np.uint32(374761393) + iy.astype(np.uint32) * np.uint32(668265263)
         + iz.astype(np.uint32) * np.uint32(2147483647) + np.uint32(seed * 1274126177 % 2 ** 32))
    h = (h ^ (h >> np.uint32(13))) * np.uint32(1274126177)
    return h ^ (h >> np.uint32(16))


def _random(ix, iy, iz, seed):
    return _hash(ix, iy, iz, seed).astype(np.float32) / np.float32(2 ** 32)


def noise(p, size, seed=0):
    """Smooth noise from 0 to 1 with bumps of the given size in metres."""
    q = np.asarray(p, dtype=np.float32) / size
    i = np.floor(q).astype(np.int32)
    f = q - i
    f = f * f * (3 - 2 * f)
    total = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) \
                    * (f[..., 2] if dz else 1 - f[..., 2])
                total = total + w * _random(i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz, seed)
    return total


def clumps(p, size, seed=0):
    """Distance to the nearest random point (0 in the middle of a clump) and a random value per clump."""
    q = np.asarray(p, dtype=np.float32) / size
    base = np.floor(q).astype(np.int32)
    best = np.full(q.shape[:-1], 9.0, dtype=np.float32)
    value = np.zeros_like(best)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                ix, iy, iz = base[..., 0] + dx, base[..., 1] + dy, base[..., 2] + dz
                ox = ix + _random(ix, iy, iz, seed) - q[..., 0]
                oy = iy + _random(ix, iy, iz, seed + 1) - q[..., 1]
                oz = iz + _random(ix, iy, iz, seed + 2) - q[..., 2]
                d = np.sqrt(ox * ox + oy * oy + oz * oz)
                closer = d < best
                value = np.where(closer, _random(ix, iy, iz, seed + 3), value)
                best = np.where(closer, d, best)
    return best, value


def mix(a, b, t):
    """Blend of two colours (names, hex codes or arrays) with a mask."""
    a = palette.rgb(a) if isinstance(a, str) else a
    b = palette.rgb(b) if isinstance(b, str) else b
    return a + (b - a) * np.clip(np.asarray(t), 0, 1)[..., None]


def solid(surface, color):
    return np.broadcast_to(palette.rgb(color), surface.p.shape).copy()


# --- atlas --------------------------------------------------------------------------------------

def pack(sizes, atlas=2048):
    """Places areas {name: (width, height)} in the atlas. Sizes are for a 2048 atlas."""
    scale = atlas / 2048
    step = 4
    line = np.zeros(atlas // step, dtype=int)        # filled height of every 4-pixel column
    placed = {}
    for name in sorted(sizes, key=lambda k: (-sizes[k][1], -sizes[k][0], k)):
        w, h = (int(np.ceil(s * scale / step)) * step for s in sizes[name])
        columns = w // step
        tops = np.array([line[i:i + columns].max() for i in range(len(line) - columns + 1)])
        i = int(np.argmin(tops))
        if tops[i] + h > atlas:
            raise ValueError("texture areas do not fit in the atlas at '%s'" % name)
        placed[name] = (i * step, int(tops[i]), w, h)
        line[i:i + columns] = tops[i] + h
    return placed


def uv_areas(placed, atlas):
    """UV rectangles inside the padding."""
    p = PADDING
    return {n: ((x + p) / atlas, (y + p) / atlas, (x + w - p) / atlas, (y + h - p) / atlas)
            for n, (x, y, w, h) in placed.items()}


def paint(parts, painters, placed, atlas):
    """Runs every painter. Returns colour, normal and mask arrays, first row at the bottom.

    Mask channels follow URP Lit: R metallic, G occlusion, A smoothness.
    """
    color = np.full((atlas, atlas, 3), 0.5, dtype=np.float32)
    normal = np.full((atlas, atlas, 3), (0.5, 0.5, 1.0), dtype=np.float32)
    mask = np.zeros((atlas, atlas, 4), dtype=np.float32)
    mask[..., 1] = 1
    done = set()
    for part in parts:
        if part.texture in done:
            continue
        done.add(part.texture)
        x, y, w, h = placed[part.texture]
        s = Surface(part, w - 2 * PADDING, h - 2 * PADDING)
        result = painters[part.texture](s)
        n = s.normal_map(result.height) if result.height is not None else np.broadcast_to((0, 0, 1.0), s.p.shape)
        m = np.zeros(s.p.shape[:2] + (4,), dtype=np.float32)
        m[..., 0], m[..., 1], m[..., 3] = result.metallic, 1, result.smoothness
        for target, value in ((color, np.clip(result.color, 0, 1)), (normal, n * 0.5 + 0.5), (mask, m)):
            target[y:y + h, x:x + w] = pad(value, s.closed)
    return color, normal, mask


def pad(values, closed):
    around = ((PADDING, PADDING), (0, 0), (0, 0))
    values = np.pad(values, around, mode="edge")
    return np.pad(values, ((0, 0), (PADDING, PADDING), (0, 0)), mode="wrap" if closed else "edge")


def fill_missing(values, valid):
    """Gives uncovered pixels the value of the nearest covered pixel in their row, then column."""
    values = np.where(valid, values, np.nan)
    for _ in range(2):
        for axis in (1, 0):
            for step in (1, -1):
                for _ in range(24):
                    hole = np.isnan(values)
                    if not hole.any():
                        return values
                    values = np.where(hole, np.roll(values, step, axis), values)
    return np.nan_to_num(values, nan=1.0)


def blur(values, radius, closed):
    """Small box blur that keeps the seam of closed shapes invisible."""
    for axis in (0, 1):
        for _ in range(2):
            mode = "wrap" if axis == 1 and closed else "edge"
            width = [(0, 0), (0, 0)]
            width[axis] = (radius + 1, radius)
            total = np.cumsum(np.pad(values, width, mode=mode), axis=axis)
            size = 2 * radius + 1
            if axis == 0:
                values = (total[size:] - total[:-size]) / size
            else:
                values = (total[:, size:] - total[:, :-size]) / size
    return values


def save(path, pixels, color=True):
    """Writes a PNG. Pixels: (height, width, 3 or 4), first row at the bottom."""
    height, width, channels = pixels.shape
    if channels == 3:
        pixels = np.concatenate([pixels, np.ones((height, width, 1), dtype=np.float32)], axis=2)
    image = bpy.data.images.new("texture", width, height, alpha=channels == 4, is_data=not color)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def save_palette(path):
    """Writes the shared palette texture that every flat-coloured model uses (see palette.uv)."""
    save(path, palette.texture()[::-1])


def bake_occlusion(objects, placed, atlas, closed, distance=0.3, samples=64):
    """Soft contact shadows, one value per atlas pixel.

    Objects are baked in order and each one sees only itself and the earlier ones, so a part that can
    be hidden goes last and leaves no shadow on the model underneath.
    """
    scene = bpy.context.scene
    engine = scene.render.engine
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.light_settings.distance = distance
    image = bpy.data.images.new("occlusion", atlas, atlas, float_buffer=True, is_data=True)
    image.pixels.foreach_set(np.full(atlas * atlas * 4, -1, dtype=np.float32))
    material = bpy.data.materials.new("occlusion_bake")
    material.use_nodes = True
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = image
    material.node_tree.nodes.active = node
    bake = scene.render.bake
    bake.margin, bake.use_clear = 0, False
    for obj in objects:
        obj.hide_render = True
    for obj in objects:
        obj.hide_render = False
        before = list(obj.data.materials)
        obj.data.materials.clear()
        obj.data.materials.append(material)
        uv = obj.data.uv_layers.active.uv
        original = np.empty(len(uv) * 2, dtype=np.float32)
        uv.foreach_get("vector", original)
        # mirrored faces share the texture, so they are moved outside the image and not baked
        flags = np.empty(len(obj.data.polygons), dtype=bool)
        obj.data.attributes["mirrored"].data.foreach_get("value", flags)
        totals = np.empty(len(flags), dtype=np.int32)
        obj.data.polygons.foreach_get("loop_total", totals)
        moved = original.reshape(-1, 2).copy()
        moved[np.repeat(flags, totals), 0] += 4
        uv.foreach_set("vector", moved.ravel())
        bpy.context.view_layer.update()
        for other in bpy.context.view_layer.objects:
            other.select_set(other == obj)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.bake(type="AO", use_clear=False, margin=0)
        obj.data.uv_layers.active.uv.foreach_set("vector", original)
        obj.data.materials.clear()
        for m in before:
            obj.data.materials.append(m)
    raw = np.empty(atlas * atlas * 4, dtype=np.float32)
    image.pixels.foreach_get(raw)
    raw = raw.reshape(atlas, atlas, 4)[..., 0]
    bpy.data.images.remove(image)
    bpy.data.materials.remove(material)
    scene.render.engine = engine
    result = np.ones((atlas, atlas), dtype=np.float32)
    for name, (x, y, w, h) in placed.items():
        p = PADDING
        area = raw[y + p:y + h - p, x + p:x + w - p]
        area = blur(fill_missing(area, area >= 0), max(1, atlas // 700), closed[name])
        result[y:y + h, x:x + w] = pad(area[..., None], closed[name])[..., 0]
    return result

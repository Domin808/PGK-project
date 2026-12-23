"""Paints the ground markers: the ring under the selected settler and the target of an order.

Run from the repository root:

    blender -b --factory-startup -P ArtSource/Characters/markers.py -- --out <folder>

Both have a light core and a dark rim, so they stay visible on snow as well as on dark ground.
"""
import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..")]

import bpy
import numpy as np

from lib import export, palette

SIZE = 512              # pixels
SPAN = 2.0              # metres covered by the whole picture
RADIUS = 0.70           # metres, middle of the ring under the settler


def picture(path, distance, core, rim, half_width, border):
    """distance: metres to the middle line of the shape. The rim lies around the core and fades out."""
    soft = 1.2 * SPAN / SIZE
    inside = lambda edge: np.clip((edge - distance) / soft + 0.5, 0, 1)
    cover = inside(half_width + border)
    mix = inside(half_width)[..., None]
    color = palette.rgb(rim) * (1 - mix) + palette.rgb(core) * mix
    pixels = np.dstack([color, cover * (0.92 + 0.08 * mix[..., 0])])
    image = bpy.data.images.new("marker", SIZE, SIZE, alpha=True)
    image.alpha_mode = "STRAIGHT"
    image.pixels.foreach_set(pixels[::-1].astype(np.float32).ravel())
    image.filepath_raw, image.file_format = path, "PNG"
    image.save()
    print("wrote", path)


def segment(x, y, a, b):
    """Distance from every pixel to the line between two points."""
    a, b = np.array(a), np.array(b)
    way = b - a
    t = np.clip(((x - a[0]) * way[0] + (y - a[1]) * way[1]) / (way @ way), 0, 1)
    return np.hypot(x - a[0] - t * way[0], y - a[1] - t * way[1])


def main():
    options = export.arguments(__doc__)
    axis = (np.arange(SIZE) + 0.5) / SIZE * SPAN - SPAN / 2
    x, y = np.meshgrid(axis, axis)
    picture(os.path.join(options.out, "Marker_Selection.png"), np.abs(np.hypot(x, y) - RADIUS),
            palette.UI["warning"], palette.UI["panel"], 0.036, 0.044)
    # four arrowheads that point at the target
    x, y = np.maximum(np.abs(x), np.abs(y)), np.minimum(np.abs(x), np.abs(y))
    distance = np.minimum(segment(x, y, (0.30, 0), (0.58, 0.28)), np.hypot(x, y) - 0.05)
    picture(os.path.join(options.out, "Marker_Order.png"), distance, palette.UI["warning"], palette.UI["panel"], 0.050, 0.060)


if __name__ == "__main__":
    main()

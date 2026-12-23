"""Builds the small pieces used by the effects of building: puffs of dust, sparks and a ring.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Buildings/effects.py -- --out Assets/_Project/Art/Buildings/VFX/Models

Pieces are about 1 m big and the particle systems in Unity scale them down, see also ArtSource/Nature/particles.py.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import numpy as np

from lib.geometry import Part, TAU
from Nature import showcase
from Nature.kit import Solid, puff


def star(points=4, inner=0.13, thickness=0.12):
    """Thick upright star that looks the same from the front and from the back."""
    a = np.arange(points * 2) / (points * 2) * TAU
    r = np.where(np.arange(points * 2) % 2, inner, 0.5)
    rim = [(x, 0, z) for x, z in zip(np.sin(a) * r, np.cos(a) * r)]
    n = len(rim)
    faces = [[i, (i + 1) % n, n] for i in range(n)] + [[(i + 1) % n, i, n + 1] for i in range(n)]
    return [Solid(rim + [(0, thickness, 0), (0, -thickness, 0)], faces, ["wood_cut"] * len(faces)).facing_out()]


def wide_ring(columns=48):
    """Thin flat ring that stays round when it grows bigger than a building."""
    a = np.arange(columns) / columns * TAU
    part = Part("ring", np.array([np.stack([np.cos(a) * r, np.sin(a) * r, np.zeros(columns)], axis=1) for r in (0.455, 0.5)]), color="wood_cut")
    part.outside = (0, 0, 1)
    return [part]


# name: (function, triangle budget)
MODELS = {
    "Particle_SandDust": (lambda: [puff((0, 0, 0), 0.5, "bedroll", 6, 8, lumps=0.07, seed=4)], 80),
    "Particle_Star": (star, 40),
    "Particle_WideRing": (wide_ring, 100),
}

if __name__ == "__main__":
    showcase.run(__doc__, MODELS)

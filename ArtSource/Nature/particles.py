"""Builds the small pieces that fly around when the settler works: chips, splinters, drops and dust.

Run from the repository root (Blender 5.3 or newer, no window needed):

    blender -b --factory-startup -P ArtSource/Nature/particles.py -- --out Assets/_Project/Art/VFX/Models

The particle systems in Unity throw these meshes, so effects need no transparent textures and share
the palette material with everything else. Pieces are about 1 m big and the effects scale them down.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))

import numpy as np

from lib.geometry import Part, TAU
from Nature import showcase
from Nature.kit import board, puff, rock


def centred(solid):
    return solid.moved(offset=-solid.vertices.mean(axis=0))


def ring():
    """Flat ring of foam, seen from above."""
    a = np.arange(20) / 20 * TAU
    rows = [np.stack([np.cos(a) * r, np.sin(a) * r, np.full(20, z)], axis=1) for r, z in ((0.45, 0.0), (0.48, 0.03), (0.51, 0.0))]
    part = Part("ring", np.array(rows), color="foam")
    part.outside = (0, 0, 1)
    return [part]


# name: (function, triangle budget)
MODELS = {
    "Particle_WoodChip": (lambda: [board((1.0, 0.42, 0.16), "wood_cut", 0.0, taper=(0.35, 0.7))], 12),
    "Particle_BarkChip": (lambda: [board((0.8, 0.50, 0.20), "bark", 0.0, taper=(0.5, 0.8))], 12),
    "Particle_StoneChip": (lambda: [centred(rock((0.9, 0.8, 0.7), 41, cuts=5, bevel=0.0))], 60),
    "Particle_RustChip": (lambda: [centred(rock((0.9, 0.7, 0.7), 44, cuts=5, bevel=0.0, color="boot"))], 60),
    "Particle_Dust": (lambda: [puff((0, 0, 0), 0.5, "stone_light", 6, 8, lumps=0.05)], 80),
    "Particle_Drop": (lambda: [puff((0, 0, 0), (0.34, 0.34, 0.5), "foam", 5, 6)], 40),
    "Particle_Ring": (ring, 80),
}

if __name__ == "__main__":
    showcase.run(__doc__, MODELS)

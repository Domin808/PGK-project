"""Colour palette of the game. The hex values must stay in sync with docs/STYLE.md.

Every group is one row of the shared palette texture, so adding a colour at the end of a group
never moves the colours that existing models already use.
"""
import numpy as np

GROUPS = {
    "hero": {
        "hat": "#A06B4A", "hat_dark": "#6B3F2A", "skin": "#FAC49C", "skin_blush": "#E58F70",
        "hair": "#573624", "eye": "#130E0C", "coat": "#C78642", "coat_stitch": "#83502A",
        "fur": "#E8D3B2", "fur_shade": "#AE9374", "shirt": "#2F5458", "glove": "#744836",
        "trousers": "#4B4135", "boot": "#8E563A", "sole": "#4A3628", "belt": "#784530",
    },
    "gear": {
        "strap": "#84503A", "satchel": "#965A39", "canvas": "#B79C75", "bedroll": "#D2BA94",
        "rope": "#B98D5E", "metal": "#D2D4D3", "metal_dark": "#5F656C", "bobber": "#D8412F",
    },
    "spring": {
        "grass": "#9CA768", "grass_dry": "#C3B67F", "grass_dark": "#66763F", "soil": "#7C6148",
        "mud": "#5E4A39", "bud": "#B7C46A", "bark": "#6B5140", "melt_snow": "#DDE5E8",
        "path": "#A58A67",
    },
    "snow": {
        "snow": "#EEF3F6", "snow_shade": "#BFD0DE", "spruce": "#3F6354", "spruce_dark": "#2C4A41",
        "ice": "#A9D3E2", "ice_deep": "#6FA9C4", "frozen_soil": "#7F8790",
    },
    "coast": {
        "sand": "#E2CB9C", "sand_wet": "#B99C70", "foam": "#F4F8F6", "water_shallow": "#5DB0B5",
        "water": "#2F7F95", "water_deep": "#1D5470",
    },
    "wood": {
        "wood_light": "#D0A06A", "wood": "#A26C3F", "wood_dark": "#6A4329", "wood_cut": "#E3C08D",
        "thatch": "#C9A95C",
    },
    "stone": {
        "stone_light": "#A9AEB1", "stone": "#7F868B", "stone_dark": "#565D64", "moss": "#77854B",
        "cliff": "#6D645C",
    },
}

UI = {
    "panel": "#16233A", "panel_raised": "#22344F", "border": "#3C5374", "text": "#F3EFE6",
    "text_muted": "#AEBBCB", "accent": "#D9944A", "accent_text": "#1B1411", "warning": "#FFD166",
    "danger": "#F0705A", "health": "#E2513F", "health_back": "#4A2230", "success": "#7DBB5A",
    "disabled": "#33415A", "disabled_text": "#9AA6B8",
}

COLORS = {name: value for group in GROUPS.values() for name, value in group.items()}

CELLS = 16
CELL_PIXELS = 8


def rgb(name):
    """sRGB colour as floats 0-1. Accepts a palette name or a hex code."""
    code = COLORS.get(name, name).lstrip("#")
    return np.array([int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)], dtype=np.float32)


def linear(name):
    """Scene-linear colour, for Blender lights and shader inputs."""
    c = rgb(name)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def uv(name):
    """Centre of the colour's cell in the shared palette texture (V grows upwards)."""
    for row, group in enumerate(GROUPS.values()):
        if name in group:
            column = list(group).index(name)
            return (column + 0.5) / CELLS, 1 - (row + 0.5) / CELLS
    raise KeyError(name)


def texture():
    """Pixels of the shared palette texture as an array (height, width, 3), first row at the top."""
    size = CELLS * CELL_PIXELS
    pixels = np.ones((size, size, 3), dtype=np.float32)
    for row, group in enumerate(GROUPS.values()):
        assert len(group) <= CELLS, "a palette group holds at most %d colours" % CELLS
        for column, name in enumerate(group):
            y, x = row * CELL_PIXELS, column * CELL_PIXELS
            pixels[y:y + CELL_PIXELS, x:x + CELL_PIXELS] = rgb(name)
    return pixels

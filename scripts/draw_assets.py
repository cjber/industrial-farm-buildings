#!/usr/bin/env python3
"""Draw the building sprite sheets in assets/.

Each sheet holds four season columns (spring, summer, fall, winter) of one
sprite; only winter differs, with snow on the roofs. Buildings with smoke get a
column of four 16x32 smoke frames under each season column, because the game
shifts draw layers by the season offset too. The factory adds its working
layers under the smoke: lit window glass, then a crate of bars. Items.png
holds the Steel Bar.

Run: python3 scripts/draw_assets.py
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"

OUTLINE = (44, 33, 38, 255)
SNOW = (238, 244, 250, 255)
SNOW_SHADE = (196, 212, 230, 255)
GLASS = (92, 140, 168, 255)
GLASS_LIGHT = (164, 206, 222, 255)
GLASS_DARK = (58, 88, 112, 255)
HAZARD_Y = (232, 184, 48, 255)
HAZARD_K = (52, 44, 44, 255)


def rect(d, x0, y0, x1, y1, c):
    """Filled rectangle with inclusive pixel corners; empty spans draw nothing."""
    if x1 < x0 or y1 < y0:
        return
    d.rectangle([x0, y0, x1, y1], fill=c)


def box(d, x0, y0, x1, y1, fill, outline=OUTLINE):
    rect(d, x0, y0, x1, y1, outline)
    rect(d, x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill)


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)


def window(d, x0, y0, w, h):
    box(d, x0, y0, x0 + w - 1, y0 + h - 1, GLASS)
    rect(d, x0 + 1, y0 + 1, x0 + w - 2, y0 + 1, GLASS_LIGHT)
    rect(d, x0 + 1, y0 + h - 2, x0 + w - 2, y0 + h - 2, GLASS_DARK)
    if w >= 6:
        mid = x0 + w // 2
        rect(d, mid, y0 + 1, mid, y0 + h - 2, OUTLINE)


def bricks(d, x0, y0, x1, y1, base):
    """Fill an area with a running-bond brick pattern."""
    rect(d, x0, y0, x1, y1, base)
    mortar = shade(base, 0.72)
    light = shade(base, 1.12)
    for row, y in enumerate(range(y0, y1 + 1, 3)):
        rect(d, x0, y, x1, y, mortar)
        off = 0 if row % 2 == 0 else 3
        for x in range(x0 + off, x1 + 1, 6):
            if y + 1 <= y1:
                rect(d, x, y + 1, x, min(y + 2, y1), mortar)
            if x + 1 <= x1 and y + 1 <= y1:
                rect(d, x + 1, y + 1, min(x + 3, x1), y + 1, light)


def corrugated(d, x0, y0, x1, y1, base, step=3):
    rect(d, x0, y0, x1, y1, base)
    dark = shade(base, 0.78)
    light = shade(base, 1.14)
    for x in range(x0, x1 + 1, step):
        rect(d, x, y0, x, y1, dark)
        if x + 1 <= x1:
            rect(d, x + 1, y0, x + 1, y1, light)


def cylinder_shades(base, w):
    """Four-tone column shading for a vertical cylinder of width w."""
    tones = [shade(base, 0.62), shade(base, 0.82), base, shade(base, 1.18)]
    out = []
    for i in range(w):
        t = (i + 0.5) / w
        v = math.sin(math.pi * t) * (1.0 - 0.45 * t)
        out.append(tones[min(3, int(v * 4.2))])
    return out


def hazard(d, x0, y, x1):
    for x in range(x0, x1 + 1):
        d.point((x, y), HAZARD_Y if (x // 2) % 2 == 0 else HAZARD_K)
        d.point((x, y + 1), HAZARD_Y if ((x + 1) // 2) % 2 == 0 else HAZARD_K)


# ---------------------------------------------------------------- warehouse
def warehouse(snow):
    w, h = 112, 96
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    wall = (132, 150, 164, 255)
    roof = (150, 76, 60, 255)
    # walls
    box(d, 2, 34, 109, 95, wall)
    corrugated(d, 3, 35, 108, 94, wall)
    # concrete plinth
    rect(d, 3, 90, 108, 94, (150, 146, 136, 255))
    rect(d, 3, 90, 108, 90, (118, 114, 106, 255))
    # pitched roof, low gable seen from the front
    for i in range(0, 22):
        y = 12 + i
        inset = max(0, 20 - i) * 2
        rect(d, 0 + inset // 2, y, w - 1 - inset // 2, y, OUTLINE)
    for i in range(1, 21):
        y = 12 + i
        inset = max(0, 20 - i) * 2
        x0, x1 = 1 + inset // 2, w - 2 - inset // 2
        for x in range(x0, x1 + 1):
            c = shade(roof, 0.8) if (x % 4 == 0) else (shade(roof, 1.1) if x % 4 == 1 else roof)
            d.point((x, y), c)
    rect(d, 0, 33, w - 1, 34, OUTLINE)
    rect(d, 1, 32, w - 2, 32, shade(roof, 0.65))
    # ridge vent
    box(d, 40, 7, 71, 13, (112, 120, 128, 255))
    for x in range(43, 70, 4):
        rect(d, x, 9, x + 1, 11, OUTLINE)
    # clerestory windows
    for x in range(8, 104, 16):
        if 40 <= x <= 64:
            continue
        window(d, x, 42, 12, 7)
    # gable sign
    box(d, 40, 38, 71, 49, (226, 214, 180, 255))
    for x in range(44, 68, 5):
        rect(d, x, 41, x + 2, 46, (70, 86, 110, 255))
    # roller door on the door tile (tile 3 of the bottom row)
    box(d, 38, 56, 73, 91, (96, 104, 112, 255))
    for y in range(58, 90, 3):
        rect(d, 39, y, 72, y, (72, 78, 86, 255))
        rect(d, 39, y + 1, 72, y + 1, (128, 136, 144, 255))
    hazard(d, 36, 92, 75)
    rect(d, 36, 54, 75, 55, (210, 160, 40, 255))
    # side loading doors
    for x0 in (10, 82):
        box(d, x0, 64, x0 + 19, 89, (170, 120, 70, 255))
        rect(d, x0 + 1, 65, x0 + 18, 65, (200, 150, 92, 255))
        d.line([(x0 + 1, 65), (x0 + 18, 88)], fill=(130, 88, 50, 255))
        d.line([(x0 + 18, 65), (x0 + 1, 88)], fill=(130, 88, 50, 255))
        rect(d, x0 + 9, 65, x0 + 10, 88, OUTLINE)
    # lamp
    rect(d, 54, 51, 57, 52, OUTLINE)
    rect(d, 55, 53, 56, 53, (255, 230, 140, 255))
    if snow:
        for i in range(1, 21):
            y = 12 + i
            inset = max(0, 20 - i) * 2
            x0, x1 = 1 + inset // 2, w - 2 - inset // 2
            rect(d, x0, y, min(x0 + 3, x1), y, SNOW)
            rect(d, max(x1 - 3, x0), y, x1, y, SNOW)
        rect(d, 21, 13, 90, 17, SNOW)
        rect(d, 21, 18, 90, 18, SNOW_SHADE)
        rect(d, 41, 7, 70, 8, SNOW)
        rect(d, 1, 31, w - 2, 32, SNOW)
    return im


# ---------------------------------------------------------------- factory
def factory(snow):
    w, h = 96, 128
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    brick = (166, 78, 58, 255)
    # smokestack at the back right
    sx0, sx1 = 72, 85
    box(d, sx0, 2, sx1, 70, brick)
    bricks(d, sx0 + 1, 3, sx1 - 1, 69, brick)
    for x, c in zip(range(sx0 + 1, sx1), cylinder_shades((150, 150, 150, 255), sx1 - sx0 - 1)):
        rect(d, x, 3, x, 3, shade(c, 0.6))
    box(d, sx0 - 1, 1, sx1 + 1, 6, (92, 92, 98, 255))
    rect(d, sx0, 2, sx1, 2, (130, 130, 138, 255))
    box(d, sx0 - 1, 24, sx1 + 1, 27, (92, 92, 98, 255))
    # sawtooth roof, three teeth
    roof = (104, 108, 118, 255)
    for t in range(3):
        x0 = 2 + t * 22
        for i in range(22):
            y = 62 - i
            rect(d, x0 + i, y, x0 + 21, y, roof)
            d.point((x0 + i, y), OUTLINE)
        # glass face on the vertical side
        rect(d, x0 + 21, 41, x0 + 22, 62, OUTLINE)
        window(d, x0 + 15, 46, 6, 15)
        rect(d, x0, 62, x0 + 22, 63, OUTLINE)
        for i in range(3, 22, 3):
            rect(d, x0 + i, 62 - i + 2, x0 + i, 61, shade(roof, 0.8))
    # walls
    box(d, 1, 62, 94, 127, brick)
    bricks(d, 2, 63, 93, 122, brick)
    rect(d, 2, 63, 93, 65, (120, 120, 126, 255))
    rect(d, 2, 66, 93, 66, OUTLINE)
    # stone plinth
    rect(d, 2, 121, 93, 126, (140, 136, 126, 255))
    rect(d, 2, 121, 93, 121, (110, 106, 98, 255))
    # arched windows
    for x in (6, 22, 62, 78):
        rect(d, x, 72, x + 11, 101, OUTLINE)
        rect(d, x + 1, 70, x + 10, 71, OUTLINE)
        rect(d, x + 3, 69, x + 8, 69, OUTLINE)
        rect(d, x + 1, 73, x + 10, 100, GLASS)
        rect(d, x + 2, 71, x + 9, 72, GLASS)
        rect(d, x + 1, 73, x + 10, 73, GLASS_LIGHT)
        for gy in (80, 88):
            rect(d, x + 1, gy, x + 10, gy, OUTLINE)
        rect(d, x + 5, 71, x + 6, 100, OUTLINE)
        rect(d, x, 102, x + 11, 103, (196, 186, 166, 255))
    # central door with canopy
    box(d, 38, 84, 57, 121, (78, 96, 88, 255))
    for y in range(87, 120, 4):
        rect(d, 39, y, 56, y, (58, 72, 66, 255))
    rect(d, 47, 85, 48, 120, OUTLINE)
    rect(d, 34, 80, 61, 82, (60, 64, 72, 255))
    rect(d, 34, 83, 61, 83, OUTLINE)
    hazard(d, 38, 122, 57)
    # clock / gauge
    d.ellipse([42, 69, 53, 78], fill=OUTLINE)
    d.ellipse([43, 70, 52, 77], fill=(236, 228, 204, 255))
    rect(d, 47, 71, 47, 74, OUTLINE)
    rect(d, 48, 74, 50, 74, OUTLINE)
    # pipe along the front
    rect(d, 2, 108, 93, 110, OUTLINE)
    rect(d, 2, 108, 37, 109, (172, 176, 182, 255))
    rect(d, 58, 108, 93, 109, (172, 176, 182, 255))
    if snow:
        for t in range(3):
            x0 = 2 + t * 22
            for i in range(22):
                y = 62 - i
                rect(d, x0 + i, y, min(x0 + i + 2, x0 + 20), y, SNOW)
        rect(d, sx0 - 1, 0, sx1 + 1, 1, SNOW)
        rect(d, 34, 79, 61, 80, SNOW)
        rect(d, 1, 61, 94, 62, SNOW)
        rect(d, 2, 63, 93, 63, SNOW_SHADE)
    return im


# ---------------------------------------------------------------- tank
def tank(snow):
    w, h = 48, 64
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    metal = (176, 184, 190, 255)
    x0, x1 = 4, 43
    cols = cylinder_shades(metal, x1 - x0 + 1)
    # legs
    for lx in (8, 22, 37):
        box(d, lx, 50, lx + 3, 62, (90, 96, 104, 255))
    d.line([(10, 52), (24, 60)], fill=OUTLINE)
    d.line([(24, 52), (38, 60)], fill=OUTLINE)
    rect(d, 6, 62, 41, 63, (120, 116, 108, 255))
    # body
    for i, c in enumerate(cols):
        rect(d, x0 + i, 12, x0 + i, 50, c)
    rect(d, x0 - 1, 12, x0 - 1, 50, OUTLINE)
    rect(d, x1 + 1, 12, x1 + 1, 50, OUTLINE)
    d.ellipse([x0, 45, x1, 54], fill=OUTLINE)
    for i, c in enumerate(cols):
        rect(d, x0 + i, 46, x0 + i, 50 + int(3 * math.sin(math.pi * (i + 0.5) / len(cols))), c)
    # dome
    d.pieslice([x0 - 1, 2, x1 + 1, 22], 180, 360, fill=OUTLINE)
    d.pieslice([x0, 3, x1, 21], 180, 360, fill=metal)
    for i, c in enumerate(cols):
        top = 12 - int(9 * math.sin(math.pi * (i + 0.5) / len(cols)))
        rect(d, x0 + i, top + 1, x0 + i, 12, c)
    # bands
    for y in (20, 34, 46):
        for i, c in enumerate(cols):
            yy = y + int(2 * math.sin(math.pi * (i + 0.5) / len(cols)))
            d.point((x0 + i, yy), shade(c, 0.7))
            d.point((x0 + i, yy + 1), shade(c, 1.1))
    # ladder
    rect(d, 31, 10, 31, 52, OUTLINE)
    rect(d, 35, 10, 35, 52, OUTLINE)
    for y in range(12, 52, 3):
        rect(d, 32, y, 34, y, (120, 124, 130, 255))
    # label
    box(d, 10, 26, 25, 32, (60, 110, 150, 255))
    rect(d, 12, 28, 23, 30, (230, 230, 220, 255))
    rect(d, 15, 28, 15, 30, (60, 110, 150, 255))
    rect(d, 19, 28, 19, 30, (60, 110, 150, 255))
    # hatch
    box(d, 20, 1, 27, 4, (120, 124, 130, 255))
    if snow:
        for i in range(len(cols)):
            top = 12 - int(9 * math.sin(math.pi * (i + 0.5) / len(cols)))
            rect(d, x0 + i, top + 1, x0 + i, top + 3, SNOW)
            d.point((x0 + i, top + 4), SNOW_SHADE)
        rect(d, 20, 0, 27, 1, SNOW)
    return im


# ---------------------------------------------------------------- smokestack
def smokestack(snow):
    w, h = 32, 96
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    brick = (156, 74, 56, 255)
    # tapered stack
    for y in range(6, 80):
        half = 6 + (y - 6) * 3 // 74
        x0, x1 = 16 - half, 15 + half
        rect(d, x0, y, x1, y, OUTLINE)
    for y in range(7, 80):
        half = 6 + (y - 6) * 3 // 74 - 1
        x0, x1 = 16 - half, 15 + half
        cols = cylinder_shades(brick, x1 - x0 + 1)
        for i, c in enumerate(cols):
            mortar = (y % 3 == 0) or ((x0 + i + (3 if (y // 3) % 2 else 0)) % 6 == 0)
            d.point((x0 + i, y), shade(c, 0.78) if mortar else c)
    # crown and bands
    box(d, 8, 2, 23, 7, (88, 88, 94, 255))
    rect(d, 9, 3, 22, 3, (128, 128, 136, 255))
    rect(d, 11, 2, 20, 2, (30, 26, 28, 255))
    for y in (30, 56):
        half = 6 + (y - 6) * 3 // 74
        box(d, 16 - half - 1, y, 15 + half + 1, y + 2, (88, 88, 94, 255))
    # base
    box(d, 3, 78, 28, 95, (138, 134, 124, 255))
    rect(d, 4, 79, 27, 80, (168, 164, 152, 255))
    box(d, 12, 84, 19, 92, (60, 52, 50, 255))
    rect(d, 13, 85, 18, 85, (210, 110, 50, 255))
    rect(d, 13, 86, 18, 86, (240, 170, 70, 255))
    if snow:
        rect(d, 8, 1, 23, 2, SNOW)
        rect(d, 3, 77, 28, 78, SNOW)
        for y in (30, 56):
            half = 6 + (y - 6) * 3 // 74
            rect(d, 16 - half - 1, y - 1, 15 + half + 1, y, SNOW)
    return im


def smoke_frames():
    """Four 16x32 frames of puffs rising and fading, stacked vertically."""
    im = Image.new("RGBA", (16, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for f in range(4):
        for k in range(3):
            phase = (f + k * 4 / 3) % 4 / 4  # 0 at the stack, 1 at the top
            cy = 28 - phase * 24
            cx = 8 + math.sin(phase * math.pi * 1.5) * 3
            r = 2.5 + phase * 3
            a = int(210 * (1 - phase) + 30)
            c = (226, 226, 232, a)
            e = (184, 184, 196, a)
            oy = f * 32
            d.ellipse([cx - r, oy + cy - r, cx + r, oy + cy + r], fill=e)
            d.ellipse([cx - r + 1, oy + cy - r, cx + r - 1, oy + cy + r - 1.5], fill=c)
    return im


# Factory layer art, under the smoke frames of each season column. Offsets match
# BuildingCatalog.FactoryGlow and FactoryCrate in Core/BuildingCatalog.cs.
FACTORY_SPRITE_H = 128
GLOW_TOP = 69
GLOW_H = 33
ARCH_X = (6, 22, 62, 78)
GLOW = [(255, 236, 170, 255), (252, 210, 120, 255), (244, 176, 84, 255), (226, 138, 60, 255)]


def factory_glow():
    """Lit glass for the four arched windows: every glass pixel of the sprite turns furnace-warm, hottest at the bottom."""
    sprite = factory(False)
    out = Image.new("RGBA", (96, GLOW_H), (0, 0, 0, 0))
    glass = {GLASS, GLASS_LIGHT, GLASS_DARK}
    for x0 in ARCH_X:
        for y in range(GLOW_TOP, GLOW_TOP + GLOW_H):
            for x in range(x0, x0 + 12):
                if sprite.getpixel((x, y)) not in glass:
                    continue
                band = (y - GLOW_TOP) * len(GLOW) // GLOW_H
                # the top pane row stays pale where the old highlight was, the rest steps warmer towards the furnace floor
                c = GLOW[0] if sprite.getpixel((x, y)) == GLASS_LIGHT else GLOW[min(len(GLOW) - 1, band)]
                out.putpixel((x, y - GLOW_TOP), c)
    return out


ITEM_PALETTE = {
    ".": (0, 0, 0, 0),
    "K": OUTLINE,
    # steel
    "H": (246, 250, 252, 255),
    "L": (204, 218, 230, 255),
    "M": (142, 162, 182, 255),
    "D": (92, 108, 128, 255),
    "s": (112, 130, 150, 255),
    # wood
    "W": (204, 152, 92, 255),
    "w": (170, 120, 70, 255),
    "d": (124, 84, 48, 255),
    # copper and gold ingots
    "c": (204, 112, 64, 255),
    "C": (244, 168, 112, 255),
    "g": (222, 168, 40, 255),
    "G": (255, 228, 128, 255),
}

# A rolled steel billet in three-quarter view: light top face, mid front face with a mill stamp, dark end face.
# Its long squared silhouette reads apart from the game's trapezoid ingots.
STEEL_BAR = [
    "................",
    "................",
    "................",
    "......KKKKKKKKK.",
    ".....KLLHLLLLLKK",
    "....KLLHLLLLLKDK",
    "...KLLHLLLLLKDDK",
    "..KLLLLLLLLKDDDK",
    ".KKKKKKKKKKKDDDK",
    ".KMMMMMMMMMKDDDK",
    ".KMMsMMsMMMKDDK.",
    ".KMMMssMMMMKDK..",
    ".KMMMMMMMMMKK...",
    ".KKKKKKKKKKK....",
    "................",
    "................",
]

# A slatted crate by the output door with a gold ingot and a steel billet on top.
CRATE = [
    "................",
    "................",
    "...KKKK.........",
    "..KGGGGK..KKKKK.",
    ".KggggggKKLLLLKK",
    ".KKKKKKKKKMMMMKD",
    "KKKKKKKKKKKKKKKK",
    "KWWWWWWWWWWWWWWK",
    "KdwwwwwwwwwwwwdK",
    "KdddddddddddddK.",
    "KdWWWWWWWWWWWdK.",
    "KdwwwwwwwwwwwdK.",
    "KdddddddddddddK.",
    "KdwwwwwwwwwwwdK.",
    "KdwwwwwwwwwwwdK.",
    "KKKKKKKKKKKKKKK.",
]


def grid(rows):
    assert all(len(r) == len(rows[0]) for r in rows), rows
    im = Image.new("RGBA", (len(rows[0]), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            im.putpixel((x, y), ITEM_PALETTE[ch])
    return im


SHEETS = {
    "Warehouse": (warehouse, False),
    "Factory": (factory, True),
    "StorageTank": (tank, False),
    "Smokestack": (smokestack, True),
}


def sheet(draw, smoky, layers=None):
    base, winter = draw(False), draw(True)
    w, h = base.size
    extra = layers.size[1] if layers else 0
    out = Image.new("RGBA", (w * 4, h + (128 if smoky else 0) + extra), (0, 0, 0, 0))
    for i in range(3):
        out.paste(base, (i * w, 0))
    out.paste(winter, (3 * w, 0))
    for i in range(4):
        if smoky:
            out.paste(smoke_frames(), (i * w, h))
        if layers:
            out.paste(layers, (i * w, h + (128 if smoky else 0)))
    return out


def factory_layers():
    out = Image.new("RGBA", (96, GLOW_H + 16), (0, 0, 0, 0))
    out.paste(factory_glow(), (0, 0))
    out.paste(grid(CRATE), (0, GLOW_H))
    return out


def main():
    ASSETS.mkdir(exist_ok=True)
    for name, (draw, smoky) in SHEETS.items():
        sheet(draw, smoky, factory_layers() if name == "Factory" else None).save(ASSETS / f"{name}.png")
    grid(STEEL_BAR).save(ASSETS / "Items.png")


if __name__ == "__main__":
    main()

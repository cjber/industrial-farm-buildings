#!/usr/bin/env python3
"""Draw media/icon-400.png: the brick factory as a 40x40 pixel grid, scaled 10x with nearest neighbour.

Every pixel is placed by hand below; the palette is Stardew's own dark outline, brick red and slate grey.
No gradients, glow, text or frame. Run: python3 scripts/icon.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SIZE = 40
SCALE = 10

PALETTE = {
    ".": (88, 132, 120),   # flat background
    "K": (44, 33, 38),     # outline
    "r": (176, 76, 56),    # brick
    "R": (138, 56, 46),    # mortar and brick shade
    "h": (206, 108, 78),   # brick highlight
    "g": (120, 128, 140),  # slate roof
    "G": (84, 90, 104),    # slate shade
    "L": (170, 178, 188),  # cornice light
    "b": (86, 138, 176),   # glass
    "l": (170, 208, 226),  # glass light
    "d": (84, 110, 88),    # door
    "D": (52, 70, 58),     # door shade
    "y": (232, 184, 48),   # hazard yellow
    "w": (236, 240, 244),  # smoke light
    "s": (190, 200, 212),  # smoke shade
    "S": (60, 98, 88),     # ground shadow
}

grid = [["."] * SIZE for _ in range(SIZE)]


def px(x, y, c):
    grid[y][x] = c


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px(x, y, c)


def window(x0, y0):
    """A 5x7 window: outline, glass, one light pixel row and a mullion."""
    rect(x0, y0, x0 + 4, y0 + 6, "K")
    rect(x0 + 1, y0 + 1, x0 + 3, y0 + 5, "b")
    rect(x0 + 1, y0 + 1, x0 + 3, y0 + 1, "l")
    rect(x0 + 2, y0 + 2, x0 + 2, y0 + 5, "K")


# ground shadow
rect(3, 37, 36, 37, "S")

# body: outline, cornice, brick
rect(4, 23, 35, 36, "K")
rect(5, 24, 34, 24, "L")
rect(5, 25, 34, 25, "G")
rect(5, 26, 34, 35, "r")
for y in (28, 31, 34):
    rect(5, y, 34, y, "R")
for i, y in enumerate((27, 30, 33)):
    for x in range(6 + (i % 2) * 3, 34, 6):
        px(x, y, "R")
rect(5, 26, 34, 26, "h")

# sawtooth roof: three teeth rising to a glazed face on the right
for x0 in (5, 13, 21):
    for dx in range(8):
        top = 21 - dx
        px(x0 + dx, top, "K")
        rect(x0 + dx, top + 1, x0 + dx, 22, "g")
        if dx < 7:
            px(x0 + dx, 22 - 1 - (dx // 3), "G")
    for y in range(15, 23):
        px(x0 + 7, y, "b")
    rect(x0 + 7, 15, x0 + 7, 16, "l")
    px(x0 + 7, 14, "K")
rect(5, 22, 28, 22, "K")

# chimney
rect(29, 9, 34, 23, "K")
rect(30, 10, 33, 22, "r")
for y in (13, 16, 19):
    rect(30, y, 33, y, "R")
rect(30, 10, 30, 22, "h")
rect(28, 7, 35, 9, "K")
rect(29, 8, 34, 8, "g")
rect(29, 9, 34, 9, "G")

# windows and door
for x in (6, 12, 24, 30):
    window(x, 27)
rect(16, 28, 23, 36, "K")
rect(17, 29, 22, 35, "d")
rect(19, 29, 20, 35, "D")
for x in (17, 19, 21):
    px(x, 35, "y")
for x in (18, 20, 22):
    px(x, 35, "K")
rect(17, 29, 22, 29, "D")

# smoke
for x, y in ((31, 5), (32, 5), (33, 5), (30, 6), (31, 6), (32, 6), (33, 6), (34, 6), (31, 4), (32, 4)):
    px(x, y, "w")
for x, y in ((30, 6), (31, 6), (34, 6), (33, 5)):
    px(x, y, "s")
for x, y in ((34, 1), (35, 1), (36, 1), (33, 2), (34, 2), (35, 2), (36, 2), (37, 2), (34, 3), (35, 3), (36, 3), (33, 3)):
    px(x, y, "w")
for x, y in ((33, 3), (33, 2), (34, 3), (37, 2)):
    px(x, y, "s")


def main():
    image = Image.new("RGBA", (SIZE, SIZE))
    for y, row in enumerate(grid):
        for x, c in enumerate(row):
            image.putpixel((x, y), PALETTE[c] + (255,))
    out = ROOT / "media" / "icon-400.png"
    out.parent.mkdir(exist_ok=True)
    image.resize((SIZE * SCALE, SIZE * SCALE), Image.NEAREST).save(out)
    print(f"Wrote {out.relative_to(ROOT)}")


if __name__ == "__main__":
    main()

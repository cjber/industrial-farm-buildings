#!/usr/bin/env python3
"""Build media/icon-400.png from the mod's own factory sprite sheet.

The icon is the spring factory sprite from assets/Factory.png with its first
smoke frame, placed on a plain solid background, scaled 2x with nearest
neighbour. No gradients, rounded corners or generated shapes.

Run: python3 scripts/build-icon.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
MEDIA = ROOT / "media"

PLAIN = (56, 78, 94, 255)


def main():
    sheet = Image.open(ASSETS / "Factory.png").convert("RGBA")
    factory = sheet.crop((0, 0, 96, 128))
    smoke = sheet.crop((0, 128, 16, 160))

    canvas = Image.new("RGBA", (200, 200), PLAIN)
    canvas.alpha_composite(factory, (52, 36))
    canvas.alpha_composite(smoke, (52 + 71, 36 - 29))

    MEDIA.mkdir(exist_ok=True)
    icon = canvas.resize((400, 400), Image.NEAREST)
    icon.save(MEDIA / "icon-400.png")
    print("Wrote media/icon-400.png")


if __name__ == "__main__":
    main()

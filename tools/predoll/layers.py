"""Splits the creation-screen figure into colour layers so the client can tint it with the player's choices.

For each of male.png / female.png in client-package/client-data/creation-doll this writes
  <name>-base.png    parts that keep their colour (belt, boots, outline, eyes)
  <name>-skin.png    \
  <name>-hair.png     | grey shading only: the client draws them through the game's hue shader with the
  <name>-shirt.png    | chosen skin, hair, shirt and trouser colours (exactly how the game colours clothes)
  <name>-pants.png   /
and <name>-layers.png, a check picture (each part in a flat colour).

Parts are found by colour plus position (hair at the top, trousers below the belt, ...); the bands per figure
are in BANDS below. Run: tools\\.venv\\Scripts\\python.exe tools\\predoll\\layers.py
"""
from __future__ import annotations

import colorsys
from pathlib import Path

from PIL import Image

DOLL = Path(__file__).resolve().parents[2] / "client-package" / "client-data" / "creation-doll"

# Fractions of the figure's height: hair above hair_end; shirt between shirt_start and shirt_end (belt band
# inside it stays base); trousers between pants_start and pants_end; below that boots (base).
BANDS = {
    "male": dict(hair_end=0.165, shirt_start=0.12, belt=(0.355, 0.40), shirt_end=0.56, pants_start=0.50, pants_end=0.835),
    "female": dict(hair_end=0.30, shirt_start=0.13, belt=(0.355, 0.40), shirt_end=0.62, pants_start=0.55, pants_end=0.835),
}
COLOURS = {"base": (90, 90, 90), "skin": (240, 170, 150), "hair": (200, 60, 200), "shirt": (60, 160, 230), "pants": (60, 200, 90)}


def is_skin(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    return r > g > b and 0.01 <= h <= 0.085 and 0.22 <= s <= 0.62 and v >= 0.42 and r - b >= 45


def classify(name, im):
    w, h = im.size
    bd = BANDS[name]
    px = im.load()
    parts = {}
    for y in range(h):
        fy = y / h
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 10:
                continue
            hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            fx = x / w
            head = 0.035 < fy < 0.215 and 0.28 < fx < 0.72
            arms = 0.27 < fy < 0.57 and (fx < 0.24 or fx > 0.76)
            long_hair = fy < bd["hair_end"] and (fx < 0.34 or fx > 0.66) and 0.02 < hh < 0.12 and v < 0.62
            if v < 0.16:
                part = "base"  # outline and deepest shadow keep their colour
            elif (head or arms) and is_skin(r, g, b):
                part = "skin"
            elif fy < 0.165 or long_hair:
                part = "hair"
            elif (bd["belt"][0] <= fy <= bd["belt"][1] or (fy <= 0.53 and fy > bd["belt"][0] and 0.42 < fx < 0.58)) and v < 0.45 and hh < 0.12:
                part = "base"  # belt and its hanging strap
            elif bd["shirt_start"] <= fy <= bd["shirt_end"] and (v >= 0.42 or fy < bd["pants_start"]):
                part = "shirt"
            elif bd["pants_start"] <= fy <= bd["pants_end"]:
                part = "pants"
            else:
                part = "base"
            parts[(x, y)] = part
    return parts


def main():
    for name in BANDS:
        src = Image.open(DOLL / f"{name}.png").convert("RGBA")
        w, h = src.size
        parts = classify(name, src)
        layers = {p: Image.new("RGBA", (w, h), (0, 0, 0, 0)) for p in COLOURS}
        check = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        sp = src.load()
        for (x, y), part in parts.items():
            r, g, b, a = sp[x, y]
            if part == "base":
                layers["base"].putpixel((x, y), (r, g, b, a))
            else:
                # grey from brightness, stretched so the hue's light and dark ends both show
                lum = 0.299 * r + 0.587 * g + 0.114 * b
                gv = max(0, min(255, int((lum - 20) * 1.25)))
                layers[part].putpixel((x, y), (gv, gv, gv, a))
            check.putpixel((x, y), COLOURS[part] + (a,))
        for part, im in layers.items():
            im.save(DOLL / f"{name}-{part}.png")
        check.save(DOLL / f"{name}-layers.png")
        counts = {p: sum(1 for v in parts.values() if v == p) for p in COLOURS}
        print(name, counts)


if __name__ == "__main__":
    main()

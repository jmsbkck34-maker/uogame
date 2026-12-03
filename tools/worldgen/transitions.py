"""One-off generator for remaps/transitions.json: which sides and corners of each sand/grass transition tile are grass.

    python tools/worldgen/transitions.py        (needs Pillow)

Bits are N, NE, E, SE, S, SW, W, NW of the tile as drawn in the texture: the top of the picture is the map
neighbour at y-1 and the right of the picture is the neighbour at x+1 (checked by render.py close-ups).
"""
import json
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
LAND = os.path.join(HERE, "..", "worldart", "land")


def mask_of(path):
    image = Image.open(path).convert("RGBA")
    w, h = image.size
    px = image.load()
    q = max(3, w // 4)
    boxes = {  # name: x0, y0, x1, y1
        "N": (q, 0, w - q, q), "NE": (w - q, 0, w, q), "E": (w - q, q, w, h - q), "SE": (w - q, h - q, w, h),
        "S": (q, h - q, w - q, h), "SW": (0, h - q, q, h), "W": (0, q, q, h - q), "NW": (0, 0, q, q),
    }
    bits = []
    for name in ("N", "NE", "E", "SE", "S", "SW", "W", "NW"):
        x0, y0, x1, y1 = boxes[name]
        seen = green = 0
        for x in range(x0, x1):
            for y in range(y0, y1):
                r, g, b, a = px[x, y]
                if a > 40:
                    seen += 1
                    green += g > r + 4
        bits.append(1 if seen and green * 2 > seen else 0)
    return bits


def main():
    found = {}
    for tile in range(0x1C, 0x4C):
        path = os.path.join(LAND, "0x%04X.png" % tile)
        if os.path.exists(path):
            bits = mask_of(path)
            if 0 < sum(bits) < 8:
                found["0x%04X" % tile] = bits
    json.dump({"_note": "sand tile id -> grass mask N NE E SE S SW W NW; made by transitions.py", **found},
              open(os.path.join(HERE, "remaps", "transitions.json"), "w"), indent=0)
    for tile, bits in found.items():
        print(tile, "".join(map(str, bits)))


if __name__ == "__main__":
    main()

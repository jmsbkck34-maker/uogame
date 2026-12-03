"""One-off generator for remaps/transitions.json: which sides and corners of each blend tile are grass.

    python tools/worldgen/transitions.py        (needs Pillow and numpy)

"sand" tiles are sand with grass at the marked sides; "dirt" tiles are dirt with grass at the marked sides.
Bits are N, NE, E, SE, S, SW, W, NW of the tile as drawn in the texture: the top of the picture is the map
neighbour at y-1 and the right of the picture is the neighbour at x+1. Checked against the real map: on ~5000
dirt/grass blend tiles the marked sides match the neighbouring ground in 82-90% of cases, and no rotation or
mirror scores better.
"""
import json
import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
LAND = os.path.join(HERE, "..", "worldart", "land")
RING = ("N", "NE", "E", "SE", "S", "SW", "W", "NW")
SAND_TILES = range(0x1C, 0x4C)
# Dirt/grass blends only: plowed fields (0x0A-0x11, 0x151-0x154) and striped paths are left out.
DIRT_TILES = [*range(0x79, 0x7D), *range(0x85, 0x9E), *range(0xA0, 0xA4), *range(0x2EE, 0x2FC),
              *range(0x367, 0x377), *range(0x780, 0x78E)]


def zone_colours(path):
    a = np.asarray(Image.open(path).convert("RGB"), dtype=float)
    h, w = a.shape[:2]
    q = max(3, w // 4)
    boxes = {"N": (q, 0, w - q, q), "NE": (w - q, 0, w, q), "E": (w - q, q, w, h - q), "SE": (w - q, h - q, w, h),
             "S": (q, h - q, w - q, h), "SW": (0, h - q, q, h), "W": (0, q, q, h - q), "NW": (0, 0, q, q),
             "C": (q, q, w - q, h - q)}
    return {k: a[y0:y1, x0:x1].reshape(-1, 3).mean(0) for k, (x0, y0, x1, y1) in boxes.items()}


def pool_colour(pool):
    return np.mean([zone_colours(os.path.join(LAND, "0x%04X.png" % t))["C"] for t in pool], 0)


def main():
    pools = json.load(open(os.path.join(HERE, "remaps", "ground.json")))
    pools = pools.get("pools", pools)

    def ids(kind):
        return [int(t, 16) if isinstance(t, str) else t for t in pools[kind]]

    grass, dirt, sand = (pool_colour(ids(k)) for k in ("grass", "dirt", "sand"))
    out = {"_note": "host kind -> tile id -> grass mask N NE E SE S SW W NW; made by transitions.py",
           "sand": {}, "dirt": {}}
    for host, tiles, own in (("sand", SAND_TILES, sand), ("dirt", DIRT_TILES, dirt)):
        for tile in tiles:
            path = os.path.join(LAND, "0x%04X.png" % tile)
            if not os.path.exists(path):
                continue
            z = zone_colours(path)
            is_grass = {k: np.linalg.norm(c - grass) < np.linalg.norm(c - own) for k, c in z.items()}
            bits = [1 if is_grass[k] else 0 for k in RING]
            if not is_grass["C"] and 0 < sum(bits) < 8:
                out[host]["0x%04X" % tile] = bits
    json.dump(out, open(os.path.join(HERE, "remaps", "transitions.json"), "w"), separators=(",", ":"))
    print({k: len(v) for k, v in out.items() if k != "_note"})


if __name__ == "__main__":
    main()

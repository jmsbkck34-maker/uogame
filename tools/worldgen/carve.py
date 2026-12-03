"""Step 2 of CARVING.md: cut a rectangle out of the map into pieces/<name>/ (git-ignored).

    python tools/worldgen/carve.py recipes/<name>.json <UO client folder or map copy>

Writes land.json (rows of [tile, z]), statics.json ([id, x, y, z, hue] relative to the corner) and preview.png.
Reads only; never writes to the map.
"""
import json
import os
import struct
import sys

import reshape
from overview import COLORS, HEIGHT, KINDS, WIDTH, building_flag_ids, land_kinds, write_png
from uofiles import LandMap, Statics  # noqa: F401 (overview puts mapforge on sys.path)

SCALE = 4


def carve(recipe, source, root):
    x1, y1, x2, y2 = recipe["from"]
    tiledata = open(os.path.join(source, "tiledata.mul"), "rb").read()
    kinds, buildings = land_kinds(tiledata), building_flag_ids(tiledata)
    land = LandMap(bytearray(open(os.path.join(source, "map0LegacyMUL.uop"), "rb").read()), "map0legacymul", WIDTH, HEIGHT)
    statics = Statics(open(os.path.join(source, "staidx0.mul"), "rb").read(),
                      open(os.path.join(source, "statics0.mul"), "rb").read(), HEIGHT)

    rows = [[list(land.get(x, y)) for x in range(x1, x2 + 1)] for y in range(y1, y2 + 1)]
    items = []
    for bx in range(x1 // 8, x2 // 8 + 1):
        for by in range(y1 // 8, y2 // 8 + 1):
            for tile, sx, sy, z, hue in statics.block_entries(bx, by):
                x, y = bx * 8 + sx, by * 8 + sy
                if x1 <= x <= x2 and y1 <= y <= y2:
                    items.append([tile, x - x1, y - y1, z, hue])

    pixels = []
    for y, row in enumerate(rows):
        line = [COLORS[KINDS[kinds[tile]]] for tile, _z in row]
        pixels.append(line)
    for tile, x, y, _z, _hue in items:
        pixels[y][x] = (200, 20, 30) if tile in buildings else (20, 60, 20)
    image = [[channel for colour in row for _ in range(SCALE) for channel in colour] for row in pixels for _ in range(SCALE)]

    out = os.path.join(root, "pieces", recipe["name"])
    os.makedirs(out, exist_ok=True)
    json.dump(rows, open(os.path.join(out, "land.json"), "w"))
    json.dump(items, open(os.path.join(out, "statics.json"), "w"))
    write_png(os.path.join(out, "preview.png"), len(rows[0]) * SCALE, len(rows) * SCALE, image)
    if recipe.get("changes"):
        piece = reshape.Piece(rows, items, lambda tile: KINDS[kinds[tile]], recipe["name"])
        reshape.apply_changes(piece, recipe["changes"], root)
        problems = reshape.validate(piece)
        if problems:
            raise SystemExit(f"{recipe['name']} is not ours yet: " + "; ".join(problems))
        reshape.write_final(piece, os.path.join(out, "final"))
    return out, len(items), sum(1 for item in items if item[0] in buildings)


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    recipe = json.load(open(sys.argv[1], encoding="utf-8"))
    out, count, walls = carve(recipe, sys.argv[2], os.path.dirname(os.path.abspath(__file__)))
    print(f"{recipe['name']}: {count} statics ({walls} wall/roof/door) -> {out}")


if __name__ == "__main__":
    main()

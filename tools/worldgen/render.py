"""Close-up of a finished piece drawn with OUR art (tools/worldart via the shard pack), not the class colours.

    python tools/worldgen/render.py <piece> [size]      (needs Pillow; run `shardpack.py build` first)

Writes out/closeups/<piece>.png (git-ignored). The piece is placed in the free test area so the real
map's decoration files cannot add anything. Only our art is drawn: nothing from the official client.
"""
import importlib.util
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ORIGIN = (6160, 32)  # free test area from CARVING.md; multiples of 8 so blocks line up


def load_preview():
    spec = importlib.util.spec_from_file_location("worldart_preview", os.path.join(HERE, "..", "worldart", "preview.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class PieceWorld:
    def __init__(self, land, statics):
        self.land_rows, self.h, self.w = land, len(land), len(land[0])
        # The canvas has 200px of headroom (50 height units); lower the whole piece so tall ridges are not cut off.
        self.drop = max(0, max(z for row in land for _t, z in row) + 25 - 50)
        self.blocks = {}
        for tile, x, y, z, _hue in statics:
            gx, gy = ORIGIN[0] + x, ORIGIN[1] + y
            self.blocks.setdefault((gx >> 3, gy >> 3), []).append((gx, gy, z - self.drop, tile))

    def land(self, x, y):
        x = min(max(x - ORIGIN[0], 0), self.w - 1)
        y = min(max(y - ORIGIN[1], 0), self.h - 1)
        tile, z = self.land_rows[y][x]
        return tile, z - self.drop

    def block_statics(self, bx, by):
        return self.blocks.get((bx, by), [])


def main():
    name = sys.argv[1]
    final = os.path.join(HERE, "pieces", name, "final")
    land = json.load(open(os.path.join(final, "land.json")))
    statics = json.load(open(os.path.join(final, "statics.json")))
    markers = json.load(open(os.path.join(final, "markers.json")))
    arg = sys.argv[2] if len(sys.argv) > 2 else "48"
    if arg == "full":  # the whole piece, shrunk to fit a screen
        from PIL import Image
        Image.MAX_IMAGE_PIXELS = None
        out = os.path.join(HERE, "out", "closeups")
        os.makedirs(out, exist_ok=True)
        path = os.path.join(out, name + "-full.png")
        preview = load_preview()
        side = max(len(land), len(land[0]))
        preview.render(PieceWorld(land, statics), preview.Art(None), ORIGIN[0], ORIGIN[1], side, path)
        image = Image.open(path)
        image.thumbnail((2400, 2400), Image.LANCZOS)
        image.save(path)
        return
    size = int(arg)
    focus = markers.get("center") or markers.get("dock")
    cx, cy = (focus[0], focus[1]) if focus else (len(land[0]) // 2, len(land) // 2)
    x0 = min(max(cx - size // 2, 0), len(land[0]) - size)
    y0 = min(max(cy - size // 2, 0), len(land) - size)
    preview = load_preview()
    out = os.path.join(HERE, "out", "closeups")
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, name + ".png")
    preview.render(PieceWorld(land, statics), preview.Art(None), ORIGIN[0] + x0, ORIGIN[1] + y0, size, path)

    if "dock" in markers:
        from PIL import Image, ImageDraw
        dx, dy, _facing = markers["dock"]
        if x0 <= dx < x0 + size and y0 <= dy < y0 + size:
            image = Image.open(path).convert("RGBA")
            sx = ((dx - x0) - (dy - y0)) * 22 + size * 22 + 22
            sy = ((dx - x0) + (dy - y0)) * 22 - land[dy][dx][1] * 4 + 200
            ImageDraw.Draw(image).ellipse((sx - 14, sy - 14, sx + 14, sy + 14), outline=(255, 40, 40, 255), width=4)
            image.save(path)


if __name__ == "__main__":
    main()

"""Renders a piece of the shard's Felucca map with the shard pack's art, to check art in place: wall
corners, roof joins, tree slices, furniture on floors.

    python preview.py 1430 1690 24 out.png               # x, y, size in tiles, output file
    python preview.py 1430 1690 24 out.png --uo "C:\\Program Files (x86)\\Electronic Arts\\Ultima Online Classic"

Without --uo, pieces that aren't ours yet are left out (you see gaps). With --uo, they're filled from your
own UO install, dimmed, so you can see your new pieces next to the old ones. That picture is for you only:
never commit or share it (it contains official art).

Run `shardpack.py build` first so the pack has your latest pieces. Terrain follows map vertex heights.
The preview uses land art and approximates the game's slope rendering.
"""
import argparse
import os
import struct
import sys
from functools import lru_cache

from PIL import Image, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from worldart import uop_hash  # noqa: E402

REPO = os.path.dirname(os.path.dirname(HERE))
MAPDATA = os.path.join(REPO, "Distribution", "MapData")
PACK = os.path.join(REPO, "Distribution", "ClientArt", "ShardPack")


def uop_table(data):
    table = {}
    nxt = struct.unpack_from("<q", data, 12)[0]
    while nxt:
        cnt, n2 = struct.unpack_from("<iq", data, nxt)
        p = nxt + 12
        for _ in range(cnt):
            off, hl, cl, dl, h = struct.unpack_from("<qiiiQ", data, p)
            p += 34
            if off:
                table[h] = (off + hl, cl)
        nxt = n2
    return table


class World:
    def __init__(self, mapdata):
        self.map = open(os.path.join(mapdata, "map0LegacyMUL.uop"), "rb").read()
        chunks = uop_table(self.map)
        self.chunk = {i: chunks.get(uop_hash(f"build/map0legacymul/{i:08d}.dat"), (None,))[0] for i in range(200)}
        self.staidx = open(os.path.join(mapdata, "staidx0.mul"), "rb").read()
        self.statics = open(os.path.join(mapdata, "statics0.mul"), "rb").read()

    def land(self, x, y):
        b = (x >> 3) * 512 + (y >> 3)
        base = self.chunk[b // 4096] + (b % 4096) * 196
        return struct.unpack_from("<Hb", self.map, base + 4 + ((y & 7) * 8 + (x & 7)) * 3)

    def block_statics(self, bx, by):
        off, ln, _ = struct.unpack_from("<iii", self.staidx, (bx * 512 + by) * 12)
        if off < 0 or ln <= 0:
            return []
        out = []
        for i in range(ln // 7):
            sid, sx, sy, sz, _ = struct.unpack_from("<HBBbH", self.statics, off + i * 7)
            out.append((bx * 8 + sx, by * 8 + sy, sz, sid))
        return out


def col(v):
    return ((v >> 10) & 31) * 255 // 31, ((v >> 5) & 31) * 255 // 31, (v & 31) * 255 // 31, 255


def decode_land(raw):
    img = Image.new("RGBA", (44, 44))
    a = 0
    for i in range(22):
        for j in range(21 - i, 21 - i + (i + 1) * 2):
            img.putpixel((j, i), col(struct.unpack_from("<H", raw, a)[0]))
            a += 2
    for i in range(22):
        for j in range(i, i + (22 - i) * 2):
            img.putpixel((j, i + 22), col(struct.unpack_from("<H", raw, a)[0]))
            a += 2
    return img


def decode_static(data, off, length):
    _, w, h = struct.unpack_from("<IHH", data, off)
    buf = data[off + 8:off + 8 + length]
    look = struct.unpack_from(f"<{h}H", buf, 0)
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for y in range(h):
        p = h * 2 + look[y] * 2
        x = 0
        while True:
            xo, run = struct.unpack_from("<HH", buf, p)
            p += 4
            if xo + run == 0:
                break
            x += xo
            for _ in range(run):
                v = struct.unpack_from("<H", buf, p)[0]
                p += 2
                if v and x < w:
                    px[x, y] = col(v)
                x += 1
    return img


class Art:
    def __init__(self, uo=None):
        self.idx = open(os.path.join(PACK, "art.idx"), "rb").read()
        self.mul = open(os.path.join(PACK, "art.mul"), "rb").read()
        self.uo = self.uo_table = None
        if uo:
            self.uo = open(os.path.join(uo, "artLegacyMUL.uop"), "rb").read()
            self.uo_table = uop_table(self.uo)

    def ours(self, index):
        if index * 12 + 12 > len(self.idx):
            return None
        off, ln, _ = struct.unpack_from("<Iii", self.idx, index * 12)
        return (off, ln) if ln > 0 else None

    @lru_cache(None)
    def get(self, index):
        """(image, is_ours) for art index (land < 0x4000, statics 0x4000+)."""
        e = self.ours(index)
        if e:
            img = decode_land(self.mul[e[0]:e[0] + 2024]) if index < 0x4000 else decode_static(self.mul, e[0], e[1])
            return img, True
        if self.uo_table is None:
            return None, False
        u = self.uo_table.get(uop_hash(f"build/artlegacymul/{index:08d}.tga"))
        if not u:
            return None, False
        img = decode_land(self.uo[u[0]:u[0] + 2024]) if index < 0x4000 else decode_static(self.uo, u[0], u[1])
        img = ImageEnhance.Brightness(img).enhance(0.55)  # dim: not ours yet
        return img, False


DECORATION = os.path.join(REPO, "Distribution", "Data", "Decoration")
_INVISIBLE = {"Spawner", "Teleporter", "KeywordTeleporter", "SkillTeleporter", "Moongate", "PublicMoongate"}


def decoration(x0, y0, size):
    """Items the decoration files place on Felucca (Britannia + Felucca folders) inside the area."""
    import glob
    import re

    out = []
    for f in glob.glob(os.path.join(DECORATION, "Britannia", "*.cfg")) + glob.glob(os.path.join(DECORATION, "Felucca", "*.cfg")):
        item = None
        for line in open(f, encoding="utf-8", errors="ignore"):
            s = line.strip()
            if not s or s.startswith("#"):
                continue
            m = re.match(r"([A-Za-z]\w*)\s+0x([0-9A-Fa-f]+)", s)
            if m:
                item = None if m.group(1) in _INVISIBLE else int(m.group(2), 16)
                continue
            m = re.match(r"(-?\d+)\s+(-?\d+)\s+(-?\d+)", s)
            if m and item is not None:
                x, y, z = int(m.group(1)), int(m.group(2)), int(m.group(3))
                if x0 <= x < x0 + size and y0 <= y < y0 + size:
                    out.append((x, y, z, item))
    return out


def slope_land(img, east, south, far):
    # Split the diamond across its horizontal diagonal. The four heights
    # are offsets from the tile's near vertex, measured in screen pixels.
    left, right = 22 + south, 22 + east
    bottom = 44 + far
    top_y = min(0, left, right, bottom)
    end_y = max(0, left, right, bottom)
    tile = Image.new("RGBA", (44, end_y - top_y))
    src = img.load()
    dest = tile.load()
    for x in range(44):
        u = (x + 0.5) / 44
        middle = left + (right - left) * u
        if u < 0.5:
            top = left * (1 - 2 * u)
            base = left + (bottom - left) * 2 * u
        else:
            top = right * (2 * u - 1)
            base = bottom + (right - bottom) * (2 * u - 1)
        inset = abs(u - 0.5) * 44
        first = 21 - min(x, 43 - x)
        last = 43 - first
        for y in range(top_y, end_y):
            # Resolve pixel centers on a shared edge consistently.
            center = y + 0.500001
            if top <= center < middle:
                v = inset + (22 - inset) * (center - top) / (middle - top)
            elif middle <= center < base:
                v = 22 + (22 - inset) * (center - middle) / (base - middle)
            else:
                continue
            dest[x, y - top_y] = src[x, min(last, max(first, int(v)))]
    return tile, top_y


def render(world, art, x0, y0, size, out):
    W, H = size * 44 + 88, size * 44 + 300
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    ox, oy = size * 22 + 22, 200
    stat = {}
    for bx in range(x0 >> 3, ((x0 + size) >> 3) + 1):
        for by in range(y0 >> 3, ((y0 + size) >> 3) + 1):
            for sx, sy, sz, sid in world.block_statics(bx, by):
                stat.setdefault((sx, sy), []).append((sz, sid))
    # Doors, signs, furniture and lamps are placed by the decoration files, not built into the map.
    for x, y, z, item_id in decoration(x0, y0, size):
        stat.setdefault((x, y), []).append((z, item_id))
    items = []
    for x in range(x0, x0 + size):
        for y in range(y0, y0 + size):
            tid, z = world.land(x, y)
            items.append((x + y, z, 0, x, y, tid, z))
            for sz, sid in stat.get((x, y), []):
                items.append((x + y, sz, 1, x, y, 0x4000 + sid, sz))
    items.sort()

    @lru_cache(maxsize=512)
    def terrain(index, east, south, far):
        return slope_land(art.get(index)[0], east, south, far)

    ours = theirs = 0
    for _, _, _, x, y, index, z in items:
        img, mine = art.get(index)
        if img is None:
            continue
        ours += mine
        theirs += not mine
        sx = (x - x0 - (y - y0)) * 22 + ox
        sy = (x - x0 + y - y0) * 22 - z * 4 + oy
        if index < 0x4000:
            east = min(x + 1, 7167)
            south = min(y + 1, 4095)
            offsets = tuple(
                (z - world.land(vx, vy)[1]) * 4
                for vx, vy in ((east, y), (x, south), (east, south))
            )
            img, offset = terrain(index, *offsets)
            canvas.alpha_composite(img, (sx - 22, sy + offset))
        else:
            px, py = sx - img.width // 2, sy + 44 - img.height
            if px >= 0 and py >= 0 and px + img.width <= W and py + img.height <= H:
                canvas.alpha_composite(img, (px, py))
    canvas.resize((W * 2 // 2, H * 2 // 2), Image.NEAREST).save(out)
    print(f"{out}: {ours} shard pieces drawn, {theirs} old pieces (dimmed)")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("x", type=int)
    ap.add_argument("y", type=int)
    ap.add_argument("size", type=int)
    ap.add_argument("out")
    ap.add_argument("--uo", help="your UO install: fill pieces that aren't ours yet (dimmed; local only)")
    ap.add_argument("--map", default=MAPDATA, help="map folder (default Distribution/MapData)")
    a = ap.parse_args()
    render(World(a.map), Art(a.uo), a.x, a.y, a.size, a.out)

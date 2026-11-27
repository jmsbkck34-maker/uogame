"""Renders a PNG overview of the generated dungeons (floor tan, entrance room green, boss room red)."""
import json, struct, sys, zlib
from uofiles import LandMap

def write_png(path, w, h, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) +
                           chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

mapdir, layout_path, out = sys.argv[1], sys.argv[2], sys.argv[3]
land = LandMap(bytearray(open(mapdir + "/map0LegacyMUL.uop", "rb").read()), "map0legacymul", 7168, 4096)
lay = json.load(open(layout_path, encoding="utf-8"))
ds = lay["dungeons"]
x1 = min(d["area"]["x1"] for d in ds); y1 = min(d["area"]["y1"] for d in ds)
x2 = max(d["area"]["x2"] for d in ds); y2 = max(d["area"]["y2"] for d in ds)
special = {}
for d in ds:
    for i, r in enumerate(d["rooms"]):
        c = (70, 200, 70) if i == d["entranceRoom"] else (220, 60, 60) if i == d["bossRoom"] else None
        if c:
            for x in range(r["x"], r["x"] + r["w"]):
                for y in range(r["y"], r["y"] + r["h"]):
                    special[(x, y)] = c
S = 2
rows = []
for y in range(y1, y2 + 1):
    row = []
    for x in range(x1, x2 + 1):
        t = land.get(x, y)[0]
        is_floor = 0x245 <= t <= 0x250
        c = (special.get((x, y)) if is_floor else None) or ((150, 120, 90) if is_floor else (10, 10, 14))
        row += list(c) * S
    for _ in range(S):
        rows.append(row)
write_png(out, (x2 - x1 + 1) * S, (y2 - y1 + 1) * S, rows)
print("saved", out)

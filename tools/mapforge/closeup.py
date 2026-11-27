"""Close-up render around a point: floor by land type, walkable decorations, blocking props."""
import json, struct, sys, zlib
from uofiles import LandMap, Statics
import themes

def write_png(path, w, h, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) +
                           chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

mapdir, uo, out = sys.argv[1], sys.argv[2], sys.argv[3]
cx, cy, half, S = int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6]), int(sys.argv[7])
land = LandMap(bytearray(open(mapdir + "/map0LegacyMUL.uop", "rb").read()), "map0legacymul", 7168, 4096)
st = Statics(open(mapdir + "/staidx0.mul", "rb").read(), open(mapdir + "/statics0.mul", "rb").read(), 4096)
td = open(uo + "/tiledata.mul", "rb").read()
base = 4 * 512 + 0x4000 * 30
def item_flags(t):
    g, i = divmod(t, 32); return struct.unpack_from("<Q", td, base + g * (4 + 32 * 41) + 4 + i * 41)[0]
LANDC = {}
for t in themes.CAVE: LANDC[t] = (120, 100, 80)
for t in themes.FLAGSTONE + themes.MARBLE: LANDC[t] = (150, 150, 165)
for t in themes.SNOW: LANDC[t] = (225, 235, 245)
for t in themes.DIRT: LANDC[t] = (140, 105, 60)
stat = {}
for bx in range((cx - half) // 8, (cx + half) // 8 + 1):
    for by in range((cy - half) // 8, (cy + half) // 8 + 1):
        for tid, x, y, z, h in st.block_entries(bx, by):
            stat.setdefault((bx * 8 + x, by * 8 + y), []).append(tid)
rows = []
for y in range(cy - half, cy + half):
    row = []
    for x in range(cx - half, cx + half):
        c = LANDC.get(land.get(x, y)[0], (8, 8, 12))
        for t in stat.get((x, y), []):
            if t in (themes.BRAZIER, themes.CAMPFIRE): c = (255, 200, 40)
            elif t in themes.LAVA: c = (255, 70, 0)
            elif item_flags(t) & 0x40: c = (60, 60, 60) if t in themes.ROCKS else (200, 40, 40)
            else: c = (90, 200, 90)
        row += list(c) * S
    for _ in range(S): rows.append(row)
write_png(out, 2 * half * S, 2 * half * S, rows)
print("saved", out)

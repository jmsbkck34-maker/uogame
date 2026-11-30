# Measure where the original paperdoll katana sits on its canvas (alpha bounding box + hand position only).
import sys, struct, zlib, os
sys.path.insert(0, r"C:\Users\jmsbl\uo-shard\tools\worldart")
from worldart import uop_hash
UO = r"C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"

def bwt_full(payload):
    symbols = list(range(256)); decoded = bytearray()
    for index in payload[4:-1]:
        v = symbols.pop(index); symbols.insert(0, v); decoded.append(v)
    counts = struct.unpack_from("<256I", decoded); total = sum(counts)
    order = sorted((i for i, c in enumerate(counts) if c), key=lambda i: -counts[i])
    active = [0]*len(order); cursors = {}; off = 1024
    for v in order:
        active[decoded[off]] = v; cursors[v] = [off+1, off+counts[v]]; off += counts[v]
    out = bytearray()
    while len(out) < total and active:
        v = active[0]; out.append(v); cur, end = cursors[v]
        if cur == end: active.pop(0)
        else:
            active.insert(decoded[cur], active.pop(0)); cursors[v][0] += 1
    return bytes(out)

def gump(gid):
    data = open(os.path.join(UO, "gumpartLegacyMUL.uop"), "rb").read()
    want = uop_hash(f"build/gumpartlegacymul/{gid:08d}.tga")
    nxt = struct.unpack_from("<q", data, 12)[0]
    while nxt:
        count, nxt2 = struct.unpack_from("<iq", data, nxt); p = nxt+12
        for _ in range(count):
            off, hl, cl, dl, key, _, comp = struct.unpack_from("<qiiiQIH", data, p); p += 34
            if off and key == want:
                raw = data[off+hl: off+hl+cl]
                return bwt_full(zlib.decompress(raw)) if comp == 3 else (zlib.decompress(raw) if comp == 1 else raw)
        nxt = nxt2

for gid in map(int, sys.argv[1:]):
    b = gump(gid)
    if b is None: print(gid, "missing"); continue
    w, h = struct.unpack_from("<ii", b); body = b[8:]
    rows = struct.unpack_from(f"<{h}I", body)
    xs=[];ys=[]; pts=[]
    for y in range(h):
        p = rows[y]*4; x = 0
        while x < w:
            col, run = struct.unpack_from("<HH", body, p); p += 4
            if col:
                xs += [x, x+run-1]; ys.append(y); pts.append((y, x, x+run-1))
            x += run
    print(gid, (w, h), "bbox x", min(xs), max(xs), "y", min(ys), max(ys))
    # coarse silhouette, 4px cells, to see angle
    for y in range(min(ys), max(ys)+1, 4):
        line = ""
        for x in range(min(xs), max(xs)+1, 3):
            line += "#" if any(r[0]//4==y//4 and r[1]<=x+2 and r[2]>=x for r in pts) else "."
        print(line)

import os
HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = os.path.join(HERE, "local")
os.makedirs(LOCAL, exist_ok=True)
os.chdir(HERE)
import sys, re, json, struct
sys.path.insert(0, r"C:\Users\jmsbl\uo-shard\tools\worldart")
from uogump import gump
from worldart import original_sizes
UO = r"C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"
def mask(gid):
    b = gump(gid)
    if b is None: return None
    w, h = struct.unpack_from("<ii", b); body = b[8:]
    rows = struct.unpack_from(f"<{h}I", body); m = [[0]*w for _ in range(h)]
    for y in range(h):
        p = rows[y]*4; x = 0
        while x < w:
            col, run = struct.unpack_from("<HH", body, p); p += 4
            if col:
                for xx in range(x, x+run): m[y][xx] = 1
            x += run
    return w, h, m
if __name__ == "__main__":
    md = open(r"C:\Users\jmsbl\uo-shard\tools\worldart\GEAR-ART-LIST.md", encoding="utf-8").read()
    rows = []
    for line in md.splitlines():
        mm = re.match(r"\| (.+?) \(`(\w+)`\) \| (.+?) \| 0x(\w+) \((\d+)\)( done)? \| 0x(\w+) \((\d+)\)( done)? \|", line)
        if not mm: continue
        name, cls, ground, _, male, mdone, _, female, fdone = mm.groups()
        statics = [(int(s, 16), "done" in rest) for s, rest in re.findall(r"0x([0-9A-F]{4})((?: done)?)", ground)]
        rows.append(dict(name=name, cls=cls, statics=statics, male=int(male), mdone=bool(mdone), female=int(female), fdone=bool(fdone)))
    sizes = original_sizes(UO)
    out = []
    for r in rows:
        for key in ("male", "female"):
            if r[key[0]+"done"]: continue
            g = mask(r[key]); 
            if g is None: r[key+"_orig"] = None; continue
            w, h, m = g
            ys = [y for y in range(h) if any(m[y])]; xs = [x for x in range(w) if any(m[y][x] for y in ys)]
            r[key+"_orig"] = dict(size=(w, h), bbox=(min(xs), min(ys), max(xs), max(ys)))
        r["static_sizes"] = {f"0x{s:04X}": sizes.get(s) for s, d in r["statics"] if not d}
        out.append(r)
    from PIL import Image
    for gid in (12, 13):
        w, h, m = mask(gid); ys = [y for y in range(h) if any(m[y])]
        im = Image.new("L", (w, h), 0)
        im.putdata([255 if m[y][x] else 0 for y in range(h) for x in range(w)])
        im.save(os.path.join(LOCAL, f"bodymask{gid}.png"))  # the body's outline, to fit armour to (local only)
        print("body", gid, (w, h), min(ys), max(ys))
    json.dump(out, open(os.path.join(LOCAL, "pieces.json"), "w"), indent=1)
    for r in out:
        print(r["cls"], r.get("male_orig"), r.get("female_orig"), r["static_sizes"])

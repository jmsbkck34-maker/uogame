import os
HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = os.path.join(HERE, "local")
os.makedirs(LOCAL, exist_ok=True)
os.chdir(HERE)
"""Cut a generated suit (drawn on the paperdoll body pose) into paperdoll pieces.
Region per piece = suit pixels inside the piece's slot (head/neck/torso/arms/hands/legs, from the body outline)
and the piece's position box on the canvas (measured from the original's placement)."""
import json, math, sys
from PIL import Image, ImageFilter, ImageChops

CROP = (20, 38, 164, 230)   # canvas area the reference image covered (x0,y0,x1,y1)

def load_suit(path, white=225):
    im = Image.open(path).convert("RGB")
    from PIL import ImageDraw
    cand = im.convert("L").point(lambda v: 255 if v >= white else 0)
    w0, h0 = cand.size
    for seed in [(0, 0), (w0 - 1, 0), (0, h0 - 1), (w0 - 1, h0 - 1), (w0 // 2, 0), (w0 // 2, h0 - 1), (0, h0 // 2), (w0 - 1, h0 // 2)]:
        if cand.getpixel(seed) == 255: ImageDraw.floodfill(cand, seed, 128)
    a = cand.point(lambda v: 0 if v == 128 else 255)   # everything not reached from the border is the figure
    W, H = CROP[2] - CROP[0], CROP[3] - CROP[1]
    rgba = im.convert("RGBA"); rgba.putalpha(a)
    small = rgba.resize((W, H), Image.LANCZOS)
    canvas = Image.new("RGBA", (260, 237), (0, 0, 0, 0))
    canvas.paste(small, (CROP[0], CROP[1]))
    al = canvas.getchannel("A").point(lambda v: 255 if v >= 128 else 0)
    canvas.putalpha(al)
    return canvas

def body_parts(gid):
    m = Image.open(os.path.join(LOCAL, f"bodymask{gid}.png")).point(lambda v: 255 if v > 127 else 0)
    px = m.load(); w, h = m.size
    x0, y0, x1, y1 = m.getbbox()
    cx = (x0 + x1) // 2
    segs = {}
    for y in range(h):
        s, row = [], [px[x, y] for x in range(w)]
        x = 0
        while x < w:
            if row[x]:
                st = x
                while x < w and row[x]: x += 1
                s.append((st, x - 1))
            x += 1
        segs[y] = s
    # torso limits: the segment holding the centre; above the armpits, keep the armpit row's limits
    torso = {}
    armpit = None
    for y in range(y0 + 25, y0 + 80):
        if len(segs[y]) >= 3: armpit = y; break
    for y in range(h):
        seg = [s for s in segs[y] if s[0] <= cx + 6 and s[1] >= cx - 6]
        if seg: torso[y] = (seg[0][0], seg[0][1])
    lim = torso[armpit]
    for y in range(y0, armpit):
        if y in torso: torso[y] = (max(torso[y][0], lim[0]), min(torso[y][1], lim[1]))
    # hands: the arm pixel farthest from each shoulder
    hands = []
    for side in (-1, 1):
        sx, sy = (lim[0] if side < 0 else lim[1]), armpit - 12
        best = None
        for y in range(armpit - 15, min(armpit + 30, 136)):
            for x in range(w):
                if px[x, y] and y in torso and ((side < 0 and x < torso[y][0] - 1) or (side > 0 and x > torso[y][1] + 1)):
                    d = (x - sx) ** 2 + (y - sy) ** 2
                    if best is None or d > best[0]: best = (d, x, y)
        hands.append(best[1:])
    return dict(mask=m, torso=torso, armpit=armpit, hands=hands, top=y0, bottom=y1)

def region(parts, slot, bbox, pad=3, hand_r=11):
    w, h = 260, 237
    r = Image.new("L", (w, h), 0); rp = r.load()
    torso, hands = parts["torso"], parts["hands"]
    bx0, by0, bx1, by1 = bbox[0] - pad, bbox[1] - pad, bbox[2] + pad, bbox[3] + pad
    for y in range(max(0, by0), min(h, by1 + 1)):
        tl, tr = torso.get(y, (0, w))
        for x in range(max(0, bx0), min(w, bx1 + 1)):
            in_torso_cols = tl - 1 <= x <= tr + 1
            near_hand = any((x - hx) ** 2 + (y - hy) ** 2 <= hand_r ** 2 for hx, hy in hands)
            if slot == "torso":
                ok = in_torso_cols or y > parts["armpit"] + 45
            elif slot == "arms":
                ok = not in_torso_cols and not near_hand
            elif slot == "hands":
                ok = near_hand
            else:
                ok = True
            if ok: rp[x, y] = 255
    return r

def cut(suit, reg):
    out = suit.copy()
    out.putalpha(ImageChops.multiply(suit.getchannel("A"), reg))
    return out

def preview(pieces, bodymask, path, scale=3):
    bg = Image.new("RGBA", (260, 237), (235, 225, 200, 255))
    body = Image.new("RGBA", (260, 237), (150, 120, 100, 255)); body.putalpha(bodymask)
    bg.alpha_composite(body)
    for p in pieces: bg.alpha_composite(p)
    bb = bodymask.getbbox()
    bg = bg.crop((bb[0] - 15, bb[1] - 15, bb[2] + 15, bb[3] + 10))
    bg.resize((bg.width * scale, bg.height * scale), Image.NEAREST).save(path)

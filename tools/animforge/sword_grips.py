"""Finds the short sword painted into the pre-class people frames, records where the hand holds it and which way it
points (the grip for the client's held-weapon sprites), and writes the frame back without it.

    tools/.venv/Scripts/python.exe tools/animforge/sword_grips.py [--preview out.png] [--write]

Run on the ORIGINAL painted frames (git history before 2 Dec 2026); the models now hold the clean ones. The grips
went to client-package/classicuo-patches/requests/player-armor/moving.json.

Blade pixels are the light, nearly grey ones (skin, hair and clothes are warm); the dark outline around them goes too.
The grip is the blade end nearest the body's middle, the angle runs from there to the tip. Where the blade crossed the
body, the hole is filled from the nearest body pixels.
"""
import argparse, json, math, os
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
MODELS = HERE / "models"
BODIES = {"1072": "preclass-human", "1007": "preclass-human-female"}
ACTIONS = ["walk_armed", "run_armed", "walk_warmode", "stand_onehanded", "attack_onehanded"]
SAT_V, SAT_S = 85, 30
DIRS = ["down", "downleft", "left", "upleft", "up"]


def blade_mask(im):
    w, h = im.size
    px = im.load()
    m = set()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            sat = max(r, g, b) - min(r, g, b)
            if a and ((max(r, g, b) >= SAT_V and sat <= SAT_S) or (max(r, g, b) >= 180 and sat <= 45)
                      or (max(r, g, b) >= 150 and sat <= 55 and r >= b >= 0.70 * r)):
                m.add((x, y))
    # drop specks: keep components of 4+ pixels
    keep, seen = set(), set()
    for p in m:
        if p in seen:
            continue
        comp, st = [], [p]
        seen.add(p)
        while st:
            q = st.pop(); comp.append(q)
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    n = (q[0] + dx, q[1] + dy)
                    if n in m and n not in seen:
                        seen.add(n); st.append(n)
        if len(comp) >= 4:
            keep.update(comp)
    return keep


def analyse(im):
    blade = blade_mask(im)
    if len(blade) < 6:
        return None, blade
    px = im.load()
    w, h = im.size
    px = im.load()
    w, h = im.size
    pts = list(blade)
    # principal axis
    mx = sum(p[0] for p in pts) / len(pts); my = sum(p[1] for p in pts) / len(pts)
    sxx = sum((p[0] - mx) ** 2 for p in pts); syy = sum((p[1] - my) ** 2 for p in pts)
    sxy = sum((p[0] - mx) * (p[1] - my) for p in pts)
    th = 0.5 * math.atan2(2 * sxy, sxx - syy)
    ux, uy = math.cos(th), math.sin(th)
    proj = [(p[0] - mx) * ux + (p[1] - my) * uy for p in pts]
    a, b = min(proj), max(proj)
    e1 = (mx + ux * a, my + uy * a); e2 = (mx + ux * b, my + uy * b)
    bb = im.getbbox()
    cx, cy = (bb[0] + bb[2]) / 2, (bb[1] + bb[3]) / 2
    d1 = (e1[0] - cx) ** 2 + (e1[1] - cy) ** 2; d2 = (e2[0] - cx) ** 2 + (e2[1] - cy) ** 2
    hilt, tip = (e1, e2) if d1 < d2 else (e2, e1)
    # grip: a little past the blade's base, into the hand
    L = math.hypot(tip[0] - hilt[0], tip[1] - hilt[1]) or 1
    gx = hilt[0] - (tip[0] - hilt[0]) / L * 2; gy = hilt[1] - (tip[1] - hilt[1]) / L * 2
    # angle counterclockwise from straight up, screen coordinates
    ang = math.degrees(math.atan2(-(tip[0] - hilt[0]), -(tip[1] - hilt[1])))
    # everything along the blade, its shading and outline included: within 2.3 px of the line, a little past both ends
    out = set()
    ex, ey = (tip[0] - hilt[0]) / L, (tip[1] - hilt[1]) / L
    for y in range(h):
        for x in range(w):
            if not px[x, y][3]:
                continue
            t = (x - hilt[0]) * ex + (y - hilt[1]) * ey
            dist = abs((x - hilt[0]) * ey - (y - hilt[1]) * ex)
            if not -2.5 <= t <= L + 2.5:
                continue
            c = px[x, y]
            grey = max(c[:3]) - min(c[:3]) <= 34 or max(c[:3]) < 75
            if dist <= 1.8 or (dist <= 3.6 and grey):
                out.add((x, y))
    return {"main": [round(gx, 1), round(gy, 1)], "weaponAngle": round(ang, 1), "len": round(L, 1),
            "hilt": [round(hilt[0], 1), round(hilt[1], 1)], "tip": [round(tip[0], 1), round(tip[1], 1)]}, blade | out


def along(im, g):
    """A blade in shadow (not found by colour): the pixels along a neighbouring frame's blade that are dark or grey."""
    px = im.load()
    w, h = im.size
    hilt, tip = g["hilt"], g["tip"]
    L = math.hypot(tip[0] - hilt[0], tip[1] - hilt[1]) or 1
    ex, ey = (tip[0] - hilt[0]) / L, (tip[1] - hilt[1]) / L
    out = set()
    for y in range(h):
        for x in range(w):
            c = px[x, y]
            if not c[3]:
                continue
            t = (x - hilt[0]) * ex + (y - hilt[1]) * ey
            if -1 <= t <= L + 3 and abs((x - hilt[0]) * ey - (y - hilt[1]) * ex) <= 3.6:
                if max(c[:3]) - min(c[:3]) <= 45 or max(c[:3]) < 90:
                    out.add((x, y))
    return out


def erase(im, gone):
    im = im.copy()
    px = im.load()
    w, h = im.size
    # decide which removed pixels were over the body: those with body pixels on both sides along x or y
    def solid(x, y):
        return 0 <= x < w and 0 <= y < h and (x, y) not in gone and px[x, y][3] > 0
    fill = {}
    for (x, y) in gone:
        inside = 0
        for dx, dy in ((1, 0), (0, 1)):
            f = any(solid(x + dx * k, y + dy * k) for k in range(1, 6))
            b = any(solid(x - dx * k, y - dy * k) for k in range(1, 6))
            inside += f and b
        if inside == 2:
            best = None
            for r in range(1, 8):
                for yy in range(y - r, y + r + 1):
                    for xx in range(x - r, x + r + 1):
                        if solid(xx, yy) and max(px[xx, yy][:3]) >= 70:
                            best = px[xx, yy]; break
                    if best: break
                if best: break
            fill[(x, y)] = best
    for p in gone:
        px[p] = fill.get(p) or (0, 0, 0, 0)
    # stray bits left beside the body (blade ends, guard corners): drop pieces under 12 pixels
    seen = set()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] and (x, y) not in seen:
                comp, st = [], [(x, y)]
                seen.add((x, y))
                while st:
                    q = st.pop(); comp.append(q)
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            n = (q[0] + dx, q[1] + dy)
                            if 0 <= n[0] < w and 0 <= n[1] < h and n not in seen and px[n][3]:
                                seen.add(n); st.append(n)
                if len(comp) < 12:
                    for q in comp:
                        px[q] = (0, 0, 0, 0)
    return im


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    ap.add_argument("--write", action="store_true", help="write the clean frames into <model>/<action>-clean and grips.json")
    a = ap.parse_args()
    grips, pv = {}, []
    for body, model in BODIES.items():
        for act in ACTIONS:
            for d in DIRS:
                folder = MODELS / model / act / d
                files = sorted(os.listdir(folder))
                ims = [Image.open(folder / f).convert("RGBA") for f in files]
                found = [analyse(im) for im in ims]
                for i, (f, im) in enumerate(zip(files, ims)):
                    g, gone = found[i]
                    if not g:
                        # the matching frame of the pair (01/02, 03/04, ...), else the nearest one with a blade
                        order = sorted(range(len(ims)), key=lambda j: (j != (i ^ 1), abs(j - i)))
                        near = next((found[j][0] for j in order if found[j][0]), None)
                        if near:
                            g = dict(near, borrowed=True)
                            gone = along(im, near)
                    clean = erase(im, gone) if g else im
                    grips.setdefault(body, {}).setdefault(act, {}).setdefault(d, []).append(g)
                    if a.write:
                        o = MODELS / model / (act + "-clean") / d
                        o.mkdir(parents=True, exist_ok=True)
                        clean.save(o / f)
                    if a.preview and body == "1072" and d in ("down", "left", "up"):
                        pv.append((act, d, im, clean, g))
    if a.write:
        (MODELS / "held-grips.json").write_text(json.dumps(grips, indent=1))
    miss = sum(1 for b in grips.values() for ac in b.values() for dd in ac.values() for g in dd if g is None)
    total = sum(1 for b in grips.values() for ac in b.values() for dd in ac.values() for g in dd)
    print(f"{total} frames, {miss} without a blade found")
    if a.preview:
        from PIL import ImageDraw
        S = 2
        rows = {}
        for act, d, im, clean, g in pv:
            rows.setdefault((act, d), []).append((im, clean, g))
        W = max(len(r) for r in rows.values())
        sh = Image.new("RGBA", (W * 2 * 90 * S, len(rows) * 80 * S), (150, 150, 150, 255))
        for j, r in enumerate(rows.values()):
            for i, (im, clean, g) in enumerate(r):
                for k, src in enumerate((im, clean)):
                    c = src.crop((27, 14, 117, 94)).resize((90 * S, 80 * S), Image.NEAREST)
                    if g and k:
                        dr = ImageDraw.Draw(c)
                        gx, gy = (g["main"][0] - 27) * S, (g["main"][1] - 14) * S
                        t = math.radians(g["weaponAngle"])
                        dr.line((gx, gy, gx - math.sin(t) * 30, gy - math.cos(t) * 30), fill=(255, 0, 0, 255), width=2)
                    sh.alpha_composite(c, ((i * 2 + k) * 90 * S, j * 80 * S))
        sh.save(a.preview)


if __name__ == "__main__":
    main()

"""Turns one generated armour sheet into the pre-class armour layers the client draws (ShardHeldEquipment).

The sheet is drawn over tools/animforge/armor_ref.py's reference: the plain man (top row) and woman (bottom row)
standing, five facings each (down, downleft, left, upleft, up), every figure placed at a known scale and spot. Each
figure is cut back out at that spot, shrunk to the 144 x 112 frame, and split into the five slots (legs, chest,
arms, hands, head) using the slot shapes already in client-package/classicuo-patches/requests/player-armor. Pixels
that match the plain body underneath are left out, so the layer only carries the armour.

    tools/.venv/Scripts/python.exe tools/animforge/armor_from_sheet.py <sheet.png> <material> [--preview out.png]
"""
import argparse
from collections import deque
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
ARMOR = REPO / "client-package" / "classicuo-patches" / "requests" / "player-armor"
MODELS = REPO / "tools" / "animforge" / "models"
DIRS = ["down", "downleft", "left", "upleft", "up"]
BODIES = [("1072", "preclass-human"), ("1007", "preclass-human-female")]
SLOTS = ["legs", "chest", "arms", "hands", "head"]  # draw order; later wins where shapes overlap
MATERIALS = ["leather", "studded", "chainmail", "plate", "bone"]
SHEET = (1536, 1024)


def placements():
    """Where each figure sits on the reference sheet: (body, dir) -> (scale, x, y, bbox)."""
    cw, ch = SHEET[0] // 5, SHEET[1] // 2
    out = {}
    for r, (body, model) in enumerate(BODIES):
        for i, d in enumerate(DIRS):
            im = Image.open(MODELS / model / "stand" / d / "01.png").convert("RGBA")
            bb = im.getbbox()
            w, h = bb[2] - bb[0], bb[3] - bb[1]
            s = int(min(cw * 0.8 / w, ch * 0.85 / h))
            out[(body, d)] = (s, i * cw + (cw - w * s) // 2, r * ch + ch - h * s - 20, bb)
    return out


def background_mask(img):
    """True where the sheet is background: flood fill from the edges over pixels close to the corner colour."""
    w, h = img.size
    px = img.load()
    bg = px[2, 2][:3]
    seen = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    while q:
        x, y = q.popleft()
        i = y * w + x
        if seen[i]:
            continue
        c = px[x, y]
        if abs(c[0] - bg[0]) + abs(c[1] - bg[1]) + abs(c[2] - bg[2]) > 36:
            continue
        seen[i] = 1
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))
    return seen


def shrink(cell, mask, s, size):
    """Block-average each s x s block; a pixel is kept when most of its block is figure."""
    w, h = size
    src = cell.load()
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    o = out.load()
    cw = cell.size[0]
    for y in range(h):
        for x in range(w):
            n = r = g = b = 0
            for yy in range(y * s, y * s + s):
                for xx in range(x * s, x * s + s):
                    if not mask[yy * cw + xx]:
                        c = src[xx, yy]
                        r += c[0]; g += c[1]; b += c[2]; n += 1
            if n * 2 >= s * s:
                o[x, y] = (r // n, g // n, b // n, 255)
    return out


def slot_shapes(body, d):
    """Union of the existing layers' shapes per slot, for this body and facing."""
    shapes = {}
    for slot in SLOTS:
        m = None
        for mat in MATERIALS:
            p = ARMOR / body / mat / d / f"{slot}.png"
            if p.exists():
                a = Image.open(p).convert("RGBA").getchannel("A")
                m = a if m is None else _max(m, a)
        shapes[slot] = m
    return shapes


def _max(a, b):
    from PIL import ImageChops
    return ImageChops.lighter(a, b)


def nearest_slot(shapes, x, y):
    best, bd = None, 1e9
    for slot, m in shapes.items():
        if m is None:
            continue
        px = m.load()
        w, h = m.size
        for r in range(1, 12):
            found = False
            for yy in range(max(0, y - r), min(h, y + r + 1)):
                for xx in range(max(0, x - r), min(w, x + r + 1)):
                    if px[xx, yy] > 0:
                        dd = (xx - x) ** 2 + (yy - y) ** 2
                        if dd < bd:
                            bd, best = dd, slot
                        found = True
            if found:
                break
    return best


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("sheet")
    ap.add_argument("material", choices=MATERIALS)
    ap.add_argument("--preview")
    ap.add_argument("--colours", type=int, default=40)
    a = ap.parse_args()

    sheet = Image.open(a.sheet).convert("RGB").resize(SHEET, Image.LANCZOS)
    bgmask = background_mask(sheet)
    place = placements()
    canvas = (144, 112)
    previews = []

    for body, model in BODIES:
        for d in DIRS:
            s, px, py, bb = place[(body, d)]
            ox, oy = px - bb[0] * s, py - bb[1] * s  # where the frame's (0, 0) lands on the sheet
            cell = Image.new("RGB", (canvas[0] * s, canvas[1] * s), sheet.getpixel((2, 2)))
            cmask = bytearray([1]) * (canvas[0] * s * canvas[1] * s)
            for y in range(canvas[1] * s):
                sy = oy + y
                if not 0 <= sy < SHEET[1]:
                    continue
                for x in range(canvas[0] * s):
                    sx = ox + x
                    if 0 <= sx < SHEET[0]:
                        # only this figure's own cell of the sheet (neighbours never bleed in)
                        if sx // (SHEET[0] // 5) != DIRS.index(d) or sy // (SHEET[1] // 2) != [b for b, _ in BODIES].index(body):
                            continue
                        cell.putpixel((x, y), sheet.getpixel((sx, sy)))
                        cmask[y * canvas[0] * s + x] = bgmask[sy * SHEET[0] + sx]
            fig = shrink(cell, cmask, s, canvas)

            base = Image.open(MODELS / model / "stand" / d / "01.png").convert("RGBA")
            bpx, fpx = base.load(), fig.load()
            shapes = slot_shapes(body, d)
            layers = {slot: Image.new("RGBA", canvas, (0, 0, 0, 0)) for slot in SLOTS}
            for y in range(canvas[1]):
                for x in range(canvas[0]):
                    c = fpx[x, y]
                    if c[3] == 0:
                        continue
                    b = bpx[x, y]
                    if b[3] and abs(c[0] - b[0]) + abs(c[1] - b[1]) + abs(c[2] - b[2]) < 30:
                        continue  # same as the plain body: not armour
                    slot = None
                    for sl in reversed(SLOTS):
                        m = shapes[sl]
                        if m is not None and m.getpixel((x, y)) > 0:
                            slot = sl
                            break
                    slot = slot or nearest_slot(shapes, x, y)
                    if slot:
                        layers[slot].putpixel((x, y), c)
            for slot, im in layers.items():
                out = ARMOR / body / a.material / d / f"{slot}.png"
                out.parent.mkdir(parents=True, exist_ok=True)
                im.save(out)

            comp = base.copy()
            for slot in SLOTS:
                comp.alpha_composite(layers[slot])
            previews.append(comp)

    if a.preview:
        S = 3
        pv = Image.new("RGBA", (144 * S * 5, 112 * S * 2), (200, 200, 200, 255))
        for i, im in enumerate(previews):
            pv.alpha_composite(im.resize((144 * S, 112 * S), Image.NEAREST), ((i % 5) * 144 * S, (i // 5) * 112 * S))
        pv.save(a.preview)
    print(f"{a.material}: 10 figures, 50 layers written")


if __name__ == "__main__":
    main()

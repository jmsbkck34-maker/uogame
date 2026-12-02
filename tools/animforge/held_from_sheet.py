"""Turns a generated sheet of 15 held items (5 x 3 grid, in pilot order) into the held sprites the client draws in a
pre-class or Bulwark character's hand (client-package/classicuo-patches/requests/bulwark-equipment/held).

Each item is cut from its grid cell, shrunk to the size of the sprite it replaces (same length, so it sits in the hand
as before), given the shard's dark outline, and placed on the 64 x 64 canvas so its handle crosses the grip point
(32, 45) exactly where the old one did.

    tools/.venv/Scripts/python.exe tools/animforge/held_from_sheet.py <sheet.png> [--preview out.png] [--scale 1.15]
"""
import argparse
from collections import deque
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
HELD = REPO / "client-package" / "classicuo-patches" / "requests" / "bulwark-equipment" / "held"
ORDER = ["Katana", "Broadsword", "Dagger", "Kryss", "Mace",
         "WarHammer", "DoubleAxe", "QuarterStaff", "Spear", "Bow",
         "Crossbow", "HeavyCrossbow", "Buckler", "HeaterShield", "MetalKiteShield"]
SHIELDS = {"Buckler", "HeaterShield", "MetalKiteShield"}
GRIP = (32, 45)
OUTLINE = (26, 16, 18, 255)


def cut(sheet, col, row):
    w, h = sheet.size
    cw, ch = w // 5, h // 3
    cell = sheet.crop((col * cw, row * ch, (col + 1) * cw, (row + 1) * ch)).convert("RGB")
    px = cell.load()
    bg = px[2, 2]
    W, H = cell.size
    seen = bytearray(W * H)
    q = deque([(x, 0) for x in range(W)] + [(x, H - 1) for x in range(W)] + [(0, y) for y in range(H)] + [(W - 1, y) for y in range(H)])
    while q:
        x, y = q.popleft()
        i = y * W + x
        if seen[i]:
            continue
        c = px[x, y]
        if abs(c[0] - bg[0]) + abs(c[1] - bg[1]) + abs(c[2] - bg[2]) > 40:
            continue
        seen[i] = 1
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < W and 0 <= ny < H:
                q.append((nx, ny))
    # Keep the item itself: its big connected pieces (specks and stray marks are dropped).
    comp = [0] * (W * H)
    sizes = {}
    label = 0
    for start in range(W * H):
        if seen[start] or comp[start]:
            continue
        label += 1
        stack = [start]
        comp[start] = label
        n = 0
        while stack:
            i = stack.pop()
            n += 1
            x, y = i % W, i // W
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1), (x - 1, y - 1), (x + 1, y + 1), (x - 1, y + 1), (x + 1, y - 1)):
                if 0 <= nx < W and 0 <= ny < H:
                    j = ny * W + nx
                    if not seen[j] and not comp[j]:
                        comp[j] = label
                        stack.append(j)
        sizes[label] = n
    biggest = max(sizes.values())
    keep = {k for k, v in sizes.items() if v >= biggest * 0.05}
    out = Image.new("RGBA", cell.size, (0, 0, 0, 0))
    o = out.load()
    for y in range(H):
        for x in range(W):
            if comp[y * W + x] in keep:
                c = px[x, y]
                o[x, y] = (c[0], c[1], c[2], 255)
    return out.crop(out.getbbox())


def outline(im):
    w, h = im.size
    out = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    out.alpha_composite(im, (1, 1))
    a = out.getchannel("A").load()
    o = out.load()
    edge = []
    for y in range(h + 2):
        for x in range(w + 2):
            if a[x, y] == 0 and any(0 <= x + dx < w + 2 and 0 <= y + dy < h + 2 and a[x + dx, y + dy] > 0
                                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                edge.append((x, y))
    for p in edge:
        o[p] = OUTLINE
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("sheet")
    ap.add_argument("--preview")
    ap.add_argument("--scale", type=float, default=1.15, help="length versus the old sprite")
    a = ap.parse_args()

    sheet = Image.open(a.sheet).convert("RGB")
    results = []
    for i, name in enumerate(ORDER):
        item = cut(sheet, i % 5, i // 5)
        old = Image.open(HELD / f"{name}.png").convert("RGBA")
        ob = old.getbbox()
        if name in SHIELDS:
            target_h = (ob[3] - ob[1]) * a.scale
        else:
            target_h = (ob[3] - ob[1]) * a.scale
        # Never past the canvas: the grip stays at y 45, so the part below it has at most 18 rows.
        rows_below = ob[3] - GRIP[1]
        frac_below = rows_below / max(1, ob[3] - ob[1])
        if frac_below > 0:
            target_h = min(target_h, 17 / frac_below)
        target_h = min(target_h, 44 / max(0.01, 1 - frac_below))
        s = target_h / item.height
        small = item.resize((max(1, round(item.width * s)), max(1, round(item.height * s))), Image.LANCZOS)
        al = small.getchannel("A").point(lambda v: 255 if v >= 110 else 0)
        small.putalpha(al)
        small = outline(small)

        # Where the old sprite crossed the grip row, relative to its bottom: keep that point of the item on (32, 45).
        rows_below = ob[3] - GRIP[1]                         # old: pixels from the grip row down to the bottom
        frac = rows_below / max(1, ob[3] - ob[1])            # as a share of its length
        gy = small.height - 1 - round(frac * (small.height - 2))  # the same share up the new item
        sa = small.getchannel("A").load()
        xs = [x for x in range(small.width) if sa[x, gy] > 0] if name not in SHIELDS else []
        gx = (min(xs) + max(xs)) / 2 if xs else small.width / 2
        canvas = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
        canvas.alpha_composite(small, (round(GRIP[0] - gx), round(GRIP[1] - gy)) if name not in SHIELDS else
                               (round(GRIP[0] - small.width / 2 + (ob[0] + ob[2]) / 2 - 32),
                                round(GRIP[1] - small.height / 2 + (ob[1] + ob[3]) / 2 - 45)))
        canvas.save(HELD / f"{name}.png")
        results.append((old, canvas))

    if a.preview:
        S = 4
        pv = Image.new("RGBA", (64 * S * 15, 64 * S * 2), (90, 90, 90, 255))
        for i, (old, new) in enumerate(results):
            pv.alpha_composite(old.resize((64 * S, 64 * S), Image.NEAREST), (i * 64 * S, 0))
            pv.alpha_composite(new.resize((64 * S, 64 * S), Image.NEAREST), (i * 64 * S, 64 * S))
        pv.save(a.preview)
    print(f"{len(results)} held sprites written")


if __name__ == "__main__":
    main()

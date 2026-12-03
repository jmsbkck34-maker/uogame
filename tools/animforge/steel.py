"""Plate armour layers rendered pale beige; this turns them into dark-to-bright steel (contrast up, cool ramp).

    tools/.venv/Scripts/python.exe tools/animforge/steel.py

Runs on models/armor3d-*-plate-*; a .steel marker in each folder stops it being applied twice (a fresh render of
the layer deletes the folder, and the marker with it).
"""
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
LO, MID, HI = (30, 33, 42), (96, 104, 118), (200, 207, 218)


def steel(im):
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r < 40 and g < 30 and b < 30):  # empty, or the dark outline
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            lum = max(0.22, min(1.0, (lum - 0.5) * 2.0 + 0.5))  # a floor: the model's dark under-layers went black
            if lum < 0.6:
                t, c0, c1 = lum / 0.6, LO, MID
            else:
                t, c0, c1 = (lum - 0.6) / 0.4, MID, HI
            px[x, y] = tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(3)) + (a,)
    return im


def grey(im):
    """The robe: a dyeable item, hued in game by brightness. Rendered cream it sat at the white end of every dye
    (a grey robe came out a glowing white ghost); neutral mid-grey shading puts dyes in the middle of their ramp."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r < 40 and g < 30 and b < 30):
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            v = int(255 * max(0.08, min(0.8, 0.45 + (lum - 0.76) * 1.2)))
            px[x, y] = (v, v, v, a)
    return im


BODY_OF = {"robe3d-preclass-male": "preclass-human", "robe3d-preclass-female": "preclass-human-female"}


def collar(robe, body):
    """The robe's neckline was cut low: the body's chest, shoulders and shirt collar showed above it. Close it with
    robe cloth up to the chin (the head, the top 10 px of the body, stays clear), outlined on top."""
    rp, bp = robe.load(), body.load()
    W, H = robe.size
    top = next((y for y in range(H) if any(bp[x, y][3] for x in range(W))), None)
    if top is None:
        return robe
    bottom = max(y for y in range(H) if any(bp[x, y][3] for x in range(W)))
    k = (bottom - top) / 68  # the thresholds are for the in-game figure (~68 px tall)
    chin = top + int(13 * k)
    for x in range(W):
        y0 = next((y for y in range(H) if rp[x, y][3]), None)
        ub = next((y for y in range(H) if bp[x, y][3]), None)
        if y0 is None or ub is None or ub >= y0:
            continue
        start = max(ub, chin)
        if start >= y0 or y0 - start > 10 * k:
            continue
        fill = rp[x, min(H - 1, y0 + 1)] if rp[x, min(H - 1, y0 + 1)][3] else rp[x, y0]
        for y in range(start, y0 + 1):
            rp[x, y] = fill
        rp[x, start] = (24, 20, 18, 255) if start == ub else rp[x, start]
    # small holes in the robe below the chin where the body showed through (shoulder specks): robe on both sides
    for _ in range(2):
        for y in range(chin, H):
            for x in range(1, W - 1):
                if rp[x, y][3] or not bp[x, y][3]:
                    continue
                reach = max(5, int(5 * k))
                left = next((rp[xx, y] for xx in range(x - 1, max(-1, x - reach), -1) if rp[xx, y][3]), None)
                right = any(rp[xx, y][3] for xx in range(x + 1, min(W, x + reach)))
                if left and right:
                    rp[x, y] = left
    # the shoes under the hem: kept as outline-dark blobs; a dark grey reads as a shoe
    dark = {(x, y) for y in range(H) for x in range(W) if rp[x, y][3] and rp[x, y][0] < 40 and rp[x, y][1] < 30}
    for x, y in dark:
        if sum((x + dx, y + dy) in dark for dx in (-1, 0, 1) for dy in (-1, 0, 1)) >= 8:
            rp[x, y] = (52, 52, 52, rp[x, y][3])
    return robe


def cloth_grey(im):
    """A whole robed body: only the robe's own grey cloth made neutral grey (dyed in game as a partial hue: just the
    grey pixels take the colour), mid-range so dyes sit in the middle of their ramp; skin, rope and boots untouched."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0 or max(r, g, b) - min(r, g, b) > 40 or max(r, g, b) < 40:
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            v = int(255 * max(0.1, min(0.85, 0.47 + (lum - 0.45) * 1.15)))
            px[x, y] = (v, v, v, a)
    return im


def is_whole(md):
    try:
        import json
        return json.loads((md / "model.json").read_text()).get("whole", False)
    except Exception:
        return False


def main():
    for md in sorted((HERE / "models").glob("robe3d-*")):
        mark, body = md / ".collar", HERE / "models" / BODY_OF.get(md.name, "")
        if mark.exists() or not body.is_dir() or is_whole(md):
            continue
        for p in md.rglob("*.png"):
            bf = body / p.relative_to(md)
            if bf.exists():
                collar(Image.open(p).convert("RGBA"), Image.open(bf).convert("RGBA")).save(p)
        mark.write_text("collar closed" + chr(10))
        print("collar:", md.name)
    for md in sorted((HERE / "models").glob("robe3d-*")):
        mark = md / ".grey"
        if mark.exists() or is_whole(md):
            continue
        for p in md.rglob("*.png"):
            grey(Image.open(p).convert("RGBA")).save(p)
        mark.write_text("dye-neutral grey applied" + chr(10))
        print("grey:", md.name)
    for md in sorted((HERE / "models").glob("armor3d-*-plate-*")):
        mark = md / ".steel"
        if mark.exists():
            continue
        for p in md.rglob("*.png"):
            steel(Image.open(p).convert("RGBA")).save(p)
        mark.write_text("steel ramp applied\n")
        print("steel:", md.name)


if __name__ == "__main__":
    main()

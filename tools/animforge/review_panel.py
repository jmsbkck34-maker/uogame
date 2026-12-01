"""A review sheet of every creature as the game will show it: reads the reskin and stand-in tables from
Custom/Creatures/CreatureModels.cs, draws each creature's model (stand, facing front-left) at its real size with its
hue applied the way the client tints (the pixel's red level picks the hue's colour), and labels it.
Stand-ins and today's new models come first, marked in gold.

    tools/.venv/Scripts/python.exe tools/animforge/review_panel.py --uo "<UO folder>" --out review.png
"""
import argparse
import json
import re
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
CS = REPO / "Projects/UOContent/Custom/Creatures/CreatureModels.cs"
MODELS = HERE / "models"

CELL_W, CELL_H, LABEL_H, COLS = 170, 150, 34, 9
BG, CELL_BG, NEW_BG = (44, 48, 56), (54, 59, 68), (70, 62, 40)
GOLD, TEXT, DIM = (240, 205, 120), (232, 228, 218), (160, 165, 175)


def load_hues(path):
    data = path.read_bytes()
    hues, off = [], 0
    while off + 4 + 8 * 88 <= len(data):
        off += 4
        for _ in range(8):
            cols = struct.unpack_from("<32H", data, off)
            hues.append([(((c >> 10) & 31) * 255 // 31, ((c >> 5) & 31) * 255 // 31, (c & 31) * 255 // 31) for c in cols])
            off += 88
    return hues


def tint(im, hue, hues):
    if not hue:
        return im
    table = hues[hue - 1]
    im = im.copy()
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = table[r >> 3] + (a,)
    return im


def parse_tables():
    src = CS.read_text(encoding="utf-8")
    consts = {}
    for line in re.findall(r"public const int ([^;]+);", src):
        for part in line.split(","):
            name, val = (s.strip() for s in part.split("="))
            consts[name] = int(val)
    arrays = {m.group(1): [int(v) for v in m.group(2).split(",")]
              for m in re.finditer(r"private static readonly int\[\] (_\w+) = \{([\d,\s]+)\}", src)}

    def body_of(tok):
        tok = tok.strip()
        return int(tok) if tok.isdigit() else consts.get(tok)

    stand = {}
    block = src[src.index("_standIns = new()"):]
    block = block[:block.index("};")]
    for m in re.finditer(r"\[typeof\((\w+)\)\]\s*=\s*\((\w+),\s*(new\[\]\s*\{([^}]*)\}|_\w+)\)", block):
        hues = [int(v) for v in m.group(4).split(",")] if m.group(4) is not None else arrays.get(m.group(3), [0])
        stand[m.group(1)] = (body_of(m.group(2)), hues)

    bodies = {}
    block = src[src.index("_bodies = new()"):]
    block = block[:block.index("};")]
    for m in re.finditer(r"\[typeof\(([\w.]+)\)\]\s*=\s*new\[\]\s*\{([\d,\s]+)\}", block):
        bodies[m.group(1).split(".")[-1]] = [int(v) for v in m.group(2).split(",")]
    return stand, bodies


def model_index():
    idx = {}
    for mj in MODELS.glob("*/model.json"):
        meta = json.loads(mj.read_text())
        idx[meta["body"]] = mj.parent
    return idx


def frame(folder):
    for d in ("downleft", "left", "down"):
        fs = sorted((folder / "stand" / d).glob("*.png")) or sorted((folder / "walk" / d).glob("*.png"))
        if fs:
            im = Image.open(fs[0]).convert("RGBA")
            return im.crop(im.getbbox()) if im.getbbox() else im
    return None


def spaced(name):
    return re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--new", default="Dragon,Drake,Llama", help="creatures with new art today (marked)")
    a = ap.parse_args()

    hues = load_hues(Path(a.uo) / "hues.mul")
    stand, bodies = parse_tables()
    idx = model_index()
    new = set(a.new.split(","))

    entries = []  # (group, name, body, hue list)
    for name, (body, hl) in stand.items():
        entries.append((0, name, body, hl, "stand-in"))
    for name in sorted(new):
        if name in bodies and name not in stand:
            entries.append((1, name, bodies[name][0], [0], "new art"))
    for name, bl in sorted(bodies.items()):
        if name not in stand and name not in new and min(bl) >= 1000:
            entries.append((2, name, bl[0], [0], ""))
    entries.sort(key=lambda e: (e[0], e[1] if e[0] == 2 else ""))

    try:
        font = ImageFont.truetype("arial.ttf", 12)
        small = ImageFont.truetype("arial.ttf", 10)
        head = ImageFont.truetype("arialbd.ttf", 18)
    except OSError:
        font = small = head = ImageFont.load_default()

    sections = [("Changed today: stand-ins and new art", [e for e in entries if e[0] < 2]),
                ("Everything else (drawn models)", [e for e in entries if e[0] == 2])]
    rows = sum((len(s[1]) + COLS - 1) // COLS for s in sections)
    W = COLS * CELL_W
    H = rows * (CELL_H + LABEL_H) + len(sections) * 34 + 10
    sheet = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    y = 6
    missing = []
    for title, items in sections:
        d.text((10, y + 6), f"{title}  ({len(items)})", fill=GOLD, font=head)
        y += 34
        for i, (group, name, body, hl, tag) in enumerate(items):
            x = (i % COLS) * CELL_W
            cy = y + (i // COLS) * (CELL_H + LABEL_H)
            d.rectangle([x + 2, cy + 2, x + CELL_W - 3, cy + CELL_H + LABEL_H - 3], fill=NEW_BG if group < 2 else CELL_BG)
            folder = idx.get(body)
            im = frame(folder) if folder else None
            if im is None:
                d.text((x + 10, cy + 60), f"no model for {body}", fill=DIM, font=small)
                missing.append(name)
            else:
                im = tint(im, hl[0], hues)
                if im.width > CELL_W - 8 or im.height > CELL_H - 8:
                    s = min((CELL_W - 8) / im.width, (CELL_H - 8) / im.height)
                    im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.NEAREST)
                sheet.paste(im, (x + (CELL_W - im.width) // 2, cy + CELL_H - im.height - 4), im)
            d.text((x + 6, cy + CELL_H), spaced(name)[:24], fill=GOLD if group < 2 else TEXT, font=font)
            sub = f"body {body}"
            if hl[0]:
                sub += f"  hue {hl[0]}" + (" (random)" if len(hl) > 1 else "")
            d.text((x + 6, cy + CELL_H + 15), sub, fill=DIM, font=small)
        y += ((len(items) + COLS - 1) // COLS) * (CELL_H + LABEL_H)
    sheet.save(a.out)
    print(f"{len(entries)} creatures -> {a.out} ({W}x{H})" + (f"; no model: {', '.join(missing)}" if missing else ""))


if __name__ == "__main__":
    main()

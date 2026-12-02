"""A showcase of the 3D characters, made from the built game frames (no new art): a picture to share and a walking GIF.

    tools/.venv/Scripts/python.exe tools/animforge/showcase.py [out folder]

Rows: the man and the woman in every outfit; dyed gear and real weapons; every kind of move; the brute in boss colours.
"""
import json, math, os, sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
M = HERE / "models"
HELD = REPO / "client-package" / "classicuo-patches" / "requests" / "bulwark-equipment" / "held"
GRIPS = json.loads((REPO / "client-package" / "classicuo-patches" / "requests" / "player-armor" / "moving.json").read_text())["bodies"]
Z = 3
CW, CH = 80 * Z, 96 * Z
BG, INK, GOLD = (24, 28, 38), (230, 224, 210), (226, 186, 92)
SLOTS = ["legs", "chest", "arms", "hands", "head"]


def font(size):
    for f in (REPO / "tools/fonts/ttf/PixelifySans.ttf", Path("C:/Windows/Fonts/georgia.ttf")):
        if f.exists():
            return ImageFont.truetype(str(f), size)
    return ImageFont.load_default()


def dye(im, rgb):
    """A rough look at the game's dye: the piece's shading in the dye colour."""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a:
                l = (r * 30 + g * 59 + b * 11) / 100 / 255
                l = min(1.0, l * 1.35)
                px[x, y] = (int(rgb[0] * l), int(rgb[1] * l), int(rgb[2] * l), a)
    return out


def frame(char, action, d, i, outfit=None, hues=None, weapon=None, shield=None):
    """One game frame: the body, its armour or robe layers, the held weapon and shield at the 3D hand."""
    body_model, body = ("preclass-human", "1072") if char == "male" else ("preclass-human-female", "1007")
    im = Image.open(M / body_model / action / d / f"{i:02d}.png").convert("RGBA")
    tag = "preclass-male" if char == "male" else "preclass-female"
    hues = hues or {}
    if outfit:
        for slot in SLOTS:
            mat = outfit.get(slot) if isinstance(outfit, dict) else outfit
            if mat:
                p = M / f"armor3d-{tag}-{mat}-{slot}" / action / d / f"{i:02d}.png"
                if p.exists():
                    layer = Image.open(p).convert("RGBA")
                    im.alpha_composite(dye(layer, hues[slot]) if slot in hues else layer)
    if hues.get("robe"):
        p = M / f"robe3d-{tag}" / action / d / f"{i:02d}.png"
        if p.exists():
            im.alpha_composite(dye(Image.open(p).convert("RGBA"), hues["robe"]))
    g = GRIPS.get(body, {}).get(action, {}).get(d)
    grip = g[i - 1] if g and i - 1 < len(g) else None
    big = Image.new("RGBA", (144 + 128, 112 + 128))
    big.alpha_composite(im, (64, 64))
    if grip and shield and len(grip) > 3 and grip[3]:
        s = Image.open(HELD / f"{shield}.png").convert("RGBA")
        big.alpha_composite(s, (round(grip[3][0] + 64 - 32), round(grip[3][1] + 64 - 45)))
    if grip and weapon:
        w = Image.open(HELD / f"{weapon}.png").convert("RGBA")
        c = Image.new("RGBA", (128, 128))
        c.alpha_composite(w, (32, 19))
        c = c.rotate(grip[2], resample=Image.NEAREST, center=(64, 64))
        big.alpha_composite(c, (round(grip[0]), round(grip[1])))
    return big.crop((64 + 32, 64, 64 + 112, 64 + 96))


def brute(action, d, i, rgb=None):
    im = Image.open(M / "brute-3d" / action / d / f"{i:02d}.png").convert("RGBA").crop((22, 0, 122, 112))
    return dye(im, rgb) if rgb else im


def cell(img, w=CW, h=CH):
    return img.resize((w, h), Image.NEAREST)


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / "3d" / "showcase"
    out.mkdir(parents=True, exist_ok=True)
    has_robe = (M / "robe3d-preclass-male").exists()
    outfits = [("Plain", None, {}), ("Leather", "leather", {}), ("Studded", "studded", {}), ("Chainmail", "chain", {}),
               ("Plate", "plate", {}), ("Bone", "bone", {}),
               ("Mixed set", {"head": "bone", "chest": "plate", "arms": "leather", "hands": "studded", "legs": "chain"}, {})]
    if has_robe:
        outfits.append(("Robe", None, {"robe": (70, 90, 190)}))
    cols = len(outfits)
    W = cols * CW + 40
    rows_h = [70, CH + 40, CH + 40, 60, CH + 40, 60, CH + 40, 60, 112 * Z + 40, 50]
    H = sum(rows_h)
    pic = Image.new("RGB", (W, H), BG)
    dr = ImageDraw.Draw(pic)
    title, head, small = font(44), font(26), font(20)
    y = 14
    dr.text((20, y), "Shardwalker - new 3D characters", font=title, fill=GOLD)
    y += rows_h[0]
    for who, char in (("The pre-class man", "male"), ("The pre-class woman", "female")):
        dr.text((20, y), who, font=head, fill=INK)
        for k, (name, outfit, hues) in enumerate(outfits):
            fr = frame(char, "stand", "downleft", 1, outfit, hues)
            pic.paste(cell(fr), (20 + k * CW, y + 30), cell(fr))
            dr.text((20 + k * CW + 10, y + CH + 10), name, font=small, fill=INK)
        y += CH + 40
    # dyes and weapons
    y += 10
    dr.text((20, y), "Real weapons in hand, dyed gear, mixed and matched", font=head, fill=INK)
    y += rows_h[3] - 10
    show = [("plate", {}, "Katana", "HeaterShield", "attack_onehanded", 3, "male"),
            ("plate", {s: (40, 40, 48) for s in SLOTS}, "Broadsword", "MetalKiteShield", "stand_onehanded", 1, "male"),
            ("leather", {s: (60, 110, 60) for s in SLOTS}, "Bow", None, "attack_bow", 3, "female"),
            ("chain", {}, "WarHammer", None, "attack_twohanded_down", 2, "male"),
            ("studded", {s: (140, 40, 40) for s in SLOTS}, "Dagger", "Buckler", "walk_armed", 3, "female"),
            ("bone", {s: (200, 190, 150) for s in SLOTS}, "Spear", None, "attack_twohanded_jab", 3, "male"),
            (None, {"robe": (120, 30, 140)}, "QuarterStaff", None, "cast_directed", 3, "female"),
            (None, {"robe": (200, 200, 205)}, "Mace", None, "walk_armed", 5, "male")]
    for k, (mat, hues, wpn, sh, act, fi, char) in enumerate(show[:cols]):
        fr = frame(char, act, "downleft", fi, mat, hues, wpn, sh)
        pic.paste(cell(fr), (20 + k * CW, y), cell(fr))
    y += rows_h[4]
    # moves
    dr.text((20, y), "29 moves from motion capture, five facings each", font=head, fill=INK)
    y += rows_h[5] - 10
    moves = [("walk_unarmed", 3, "Walk"), ("run_armed", 2, "Run"), ("attack_onehanded", 4, "Slash"),
             ("attack_twohanded_wide", 3, "Spin"), ("attack_bow", 4, "Bow"), ("cast_area", 4, "Spell"),
             ("gethit", 3, "Hit"), ("die1", 6, "Death")]
    for k, (act, fi, label) in enumerate(moves[:cols]):
        fr = frame("male", act, "left", fi, "chain", {}, "Broadsword" if "bow" not in act else "Bow")
        pic.paste(cell(fr), (20 + k * CW, y), cell(fr))
        dr.text((20 + k * CW + 10, y + CH - 18), label, font=small, fill=INK)
    y += rows_h[6]
    # the brute
    dr.text((20, y), "The brute: one 3D monster base, a colour per boss", font=head, fill=INK)
    y += rows_h[7] - 10
    bosses = [(None, "Base"), ((150, 60, 40), "Grubnak"), ((90, 140, 60), "Grumbleguts"), ((150, 30, 30), "Orc Warlord"),
              ((40, 130, 130), "Ratman Chief")]
    for k, (rgb, label) in enumerate(bosses):
        fr = brute("attack_unarmed1" if k % 2 else "walk_unarmed", "downleft", 3, rgb)
        c = fr.resize((100 * Z, 112 * Z), Image.NEAREST)
        pic.paste(c, (20 + k * (100 * Z - 20), y), c)
        dr.text((20 + k * (100 * Z - 20) + 20, y + 112 * Z - 10), label, font=small, fill=INK)
    y += rows_h[8]
    dr.text((20, y), "Every frame is rendered from rigged 3D models and drawn as pixel sprites for the ClassicUO client.",
            font=small, fill=(150, 150, 160))
    pic.save(out / "shardwalker-3d-showcase.png")

    # the walking GIF: every outfit, man above and woman below
    frames = []
    for i in range(1, 9):
        g = Image.new("RGB", (cols * CW + 40, CH * 2 + 30), BG)
        for r, char in enumerate(("male", "female")):
            for k, (name, outfit, hues) in enumerate(outfits):
                fr = frame(char, "walk_armed", "down", i, outfit, hues, "Broadsword", None)
                g.paste(cell(fr), (20 + k * CW, 10 + r * CH), cell(fr))
        frames.append(g)
    frames[0].save(out / "shardwalker-3d-walk.gif", save_all=True, append_images=frames[1:], duration=110, loop=0)
    print("wrote", out / "shardwalker-3d-showcase.png", "and", out / "shardwalker-3d-walk.gif")


if __name__ == "__main__":
    main()

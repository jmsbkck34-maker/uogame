import os
HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = os.path.join(HERE, "local")
os.makedirs(LOCAL, exist_ok=True)
os.chdir(HERE)
import json, os
from PIL import Image, ImageOps, ImageDraw
from cut import load_suit, body_parts, region, cut, preview
from fitweapon import cutout, fit, P

OUT = os.path.join(HERE, "out"); os.makedirs(OUT, exist_ok=True)
parts = {12: body_parts(12), 13: body_parts(13)}


def no_skin(img):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a and r > 150 and g > 95 and b > 70 and r - b > 35 and r - g < 75 and r >= g >= b:
                px[x, y] = (0, 0, 0, 0)
    return img


def no_white(img, limit=215):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a and min(r, g, b) > limit:
                px[x, y] = (0, 0, 0, 0)
    return img


def no_cloth(img):
    """Drop the plain blue-grey trousers under a leather top (leather is warm; the trousers are cool)."""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a and b > r + 3 and max(r, g, b) > 45:
                px[x, y] = (0, 0, 0, 0)
    return img


def leather_bottom(img, top):
    """Lowest row (from `top` down) that still holds brown leather, so trousers below are left out."""
    px = img.load(); last = None
    for y in range(top, img.height):
        if sum(1 for x in range(img.width) if px[x, y][3] and px[x, y][0] - px[x, y][2] > 25) >= 4:
            last = y
        elif last is not None and y > last + 3:
            break  # the leather has ended (skin above it, e.g. a strapless top, is skipped)
    return last if last is not None else img.height - 1


def clean(img, min_px=12):
    """Drop specks: connected pieces smaller than min_px pixels."""
    a = img.getchannel("A"); w, h = a.size; ap = a.load(); seen = set()
    for y in range(h):
        for x in range(w):
            if ap[x, y] and (x, y) not in seen:
                comp, st = [], [(x, y)]; seen.add((x, y))
                while st:
                    cx, cy = st.pop(); comp.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < w and 0 <= ny < h and ap[nx, ny] and (nx, ny) not in seen:
                            seen.add((nx, ny)); st.append((nx, ny))
                if len(comp) < min_px:
                    for p in comp:
                        ap[p] = 0
    img.putalpha(a); return img


def gid(cls, g):
    return P[cls]["male" if g == 12 else "female"]


def save_gump(img, g_id):
    img.save(f"{OUT}/gump_0x{g_id:04X}.png")


ARMOUR = {
    ("leather_m", 12): [("LeatherCap", "torso", "skin"), ("LeatherGorget", "torso"), ("LeatherChest", "torso"), ("LeatherArms", "arms"), ("LeatherGloves", "hands"), ("LeatherLegs", "any")],
    ("leather_f", 13): [("LeatherCap", "torso", "skin"), ("LeatherGorget", "torso"), ("LeatherChest", "torso"), ("LeatherArms", "arms"), ("LeatherGloves", "hands"), ("LeatherLegs", "any")],
    ("studded_m", 12): [("StuddedGorget", "torso", "white"), ("StuddedChest", "torso"), ("StuddedArms", "arms"), ("StuddedGloves", "hands"), ("StuddedLegs", "any")],
    ("studded_f", 13): [("StuddedGorget", "torso", "white"), ("StuddedChest", "torso"), ("StuddedArms", "arms"), ("StuddedGloves", "hands"), ("StuddedLegs", "any")],
    ("chain_m", 12): [("ChainCoif", "torso", "skin"), ("ChainChest", "torso"), ("RingmailArms", "arms"), ("ChainLegs", "any")],
    ("chain_f", 13): [("ChainCoif", "torso", "skin"), ("ChainChest", "torso"), ("RingmailArms", "arms"), ("ChainLegs", "any")],
    ("plate_m", 12): [("PlateHelm", "torso"), ("PlateGorget", "torso"), ("PlateChest", "torso"), ("PlateArms", "arms"), ("PlateGloves", "hands"), ("PlateLegs", "any")],
    ("plate_f", 13): [("PlateHelm", "torso"), ("PlateGorget", "torso"), ("PlateChest", "torso"), ("PlateArms", "arms"), ("PlateGloves", "hands"), ("PlateLegs", "any"), ("FemalePlateChest", "torso")],
}
# Female-only outfits: the same art serves the male and female paperdoll (the originals share one placement).
FEMALE_ONLY = {
    "leather_f_top_skirt": [("FemaleLeatherChest", "torso", "top"), ("LeatherSkirt", "any", "skirt")],
    "leather_f_bustier_shorts": [("LeatherBustierArms", "torso", "top"), ("LeatherShorts", "any", "shorts")],
    "studded_f_top": [("FemaleStuddedChest", "torso", "top")],
    "studded_f_bustier": [("StuddedBustierArms", "torso", "top")],
}
BOTTOMS = json.load(open(os.path.join(LOCAL, "bottoms.json"))) if os.path.exists(os.path.join(LOCAL, "bottoms.json")) else {}

cuts = {}
for (suit, g), lst in ARMOUR.items():
    s = load_suit(f"source/suits/{suit}.jpg"); pcs = []
    for item in lst:
        cls, slot = item[0], item[1]; flags = item[2] if len(item) > 2 else ""
        bb = list(P[cls]["male_orig" if g == 12 else "female_orig"]["bbox"])
        if cls in BOTTOMS: bb[3] = BOTTOMS[cls]
        pc = cut(s, region(parts[g], slot, bb, pad=1 if slot != "any" else 3))
        if "skin" in flags:
            no_skin(pc)
        if "white" in flags or "skin" in flags or "leather" in suit or "studded" in suit:
            no_white(pc, 175 if "Gorget" in cls else 215)  # blank faces and the paper-white background left inside outlines
        pc = clean(pc); pcs.append(pc); cuts[(cls, g)] = pc
        if cls != "FemalePlateChest":
            save_gump(pc, gid(cls, g))
    preview(pcs, parts[g]["mask"], os.path.join(OUT, f"prev_{suit}.png"))

for suit, lst in FEMALE_ONLY.items():
    s = load_suit(f"source/suits/{suit}.jpg"); pcs = []
    for cls, slot, kind in lst:
        bb = list(P[cls]["female_orig"]["bbox"])
        if kind == "skirt":
            bb[3] += 18
        if cls in BOTTOMS:
            bb[3] = BOTTOMS[cls]
        pc = clean(no_skin(cut(s, region(parts[13], slot, bb, pad=2))))
        if kind == "top":
            yb = leather_bottom(pc, bb[1]); BOTTOMS[cls] = yb
            pc = clean(no_skin(cut(s, region(parts[13], slot, bb[:3] + [yb], pad=0))))
            no_cloth(pc); no_white(pc); pc = clean(pc, 30)
        pcs.append(pc); cuts[(cls, 13)] = pc
        save_gump(pc, gid(cls, 13)); save_gump(pc, gid(cls, 12))
    preview(pcs, parts[13]["mask"], os.path.join(OUT, f"prev_{suit}.png"))

fp = cuts[("FemalePlateChest", 13)]
save_gump(fp, gid("FemalePlateChest", 13)); save_gump(fp, gid("FemalePlateChest", 12))

# ---- weapons and shields
sheet1 = Image.open("source/weapons/sheet1.jpg"); sheet2 = Image.open("source/weapons/sheet2.jpg"); shields = Image.open("source/weapons/shields.jpg")
W1, H1 = sheet1.size; W2, H2 = sheet2.size; WS, HS = shields.size
src = {
    "Broadsword": cutout(sheet1, crop=(0, 0, W1 // 4 + 20, H1)),
    "DoubleAxe": cutout(sheet1, crop=(3 * W1 // 4 - 40, 0, W1, H1)),
    "WarHammer": cutout(sheet2, crop=(0, 0, W2 // 3 - 30, H2)),
    "Spear": cutout(sheet2, crop=(3 * W2 // 4, 0, W2, H2)),
    "Mace": cutout(Image.open("source/weapons/Mace.jpg")), "QuarterStaff": cutout(Image.open("source/weapons/QuarterStaff.jpg")),
    "Dagger": cutout(Image.open("source/weapons/Dagger.jpg")), "Kryss": cutout(Image.open("source/weapons/Kryss.jpg")),
    "Crossbow": cutout(Image.open("source/weapons/Crossbow.jpg")), "HeavyCrossbow": cutout(Image.open("source/weapons/HeavyCrossbow.jpg")),
    "Buckler": cutout(shields, crop=(0, 0, WS // 3 - 10, HS)),
    "MetalKiteShield": cutout(shields, crop=(WS // 3 - 10, 0, 2 * WS // 3 - 20, HS)),
    "HeaterShield": cutout(shields, crop=(2 * WS // 3 - 20, 0, WS, HS)),
}
# The bow came without a string: draw one between the tips.
bow = cutout(Image.open("source/weapons/Bow.jpg")); a = bow.getchannel("A")
ys = [y for y in range(bow.height) if a.crop((0, y, bow.width, y + 1)).getbbox()]
def xs_at(y):
    bb = a.crop((0, y, bow.width, y + 1)).getbbox(); return bb[0]
top, bot = (xs_at(ys[0] + 8), ys[0] + 8), (xs_at(ys[-1] - 8), ys[-1] - 8)
ImageDraw.Draw(bow).line([top, bot], fill=(120, 95, 70, 255), width=26); src["Bow"] = bow
# Shields take their ground pictures' colours (kite: silver and white halves; buckler: bronze).
k = src["MetalKiteShield"]; al = k.getchannel("A"); k = ImageOps.grayscale(k.convert("RGB")).convert("RGBA"); k.putalpha(al); src["MetalKiteShield"] = k
bk = src["Buckler"]; al = bk.getchannel("A")
bk = ImageOps.colorize(ImageOps.grayscale(bk.convert("RGB")), (40, 22, 8), (235, 190, 120)).convert("RGBA"); bk.putalpha(al); src["Buckler"] = bk
for cls, img in src.items():
    widen = 1.05 if cls in ("Buckler", "MetalKiteShield", "HeaterShield", "Crossbow", "HeavyCrossbow", "DoubleAxe") else 1.25
    g = fit(img, cls, widen=widen)
    save_gump(g, P[cls]["male"]); save_gump(g, P[cls]["female"])
    g.save(f"{OUT}/w_{cls}.png")


# ---- ground pictures not drawn yet: the piece itself laid at an angle, original size; other facing mirrored
def ground(img, size, tilt=0):
    img = img.crop(img.getchannel("A").getbbox())
    if tilt:
        img = img.rotate(tilt, resample=Image.BICUBIC, expand=True); img = img.crop(img.getchannel("A").getbbox())
    s = min((size[0] - 2) / img.width, (size[1] - 2) / img.height)
    sm = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))), Image.LANCZOS)
    sm.putalpha(sm.getchannel("A").point(lambda v: 255 if v >= 110 else 0))
    c = Image.new("RGBA", size, (0, 0, 0, 0)); c.alpha_composite(sm, ((size[0] - sm.width) // 2, (size[1] - sm.height) // 2)); return c


# High-resolution cut of each female-only piece for its ground picture (the paperdoll cut is too small).
def big_piece(suit, cls, kind):
    im = Image.open(f"source/suits/{suit}.jpg").convert("RGB")
    s = load_suit(f"source/suits/{suit}.jpg")
    reg = region(parts[13], "torso" if kind == "top" else "any", list(P[cls]["female_orig"]["bbox"]) if cls not in BOTTOMS else
                 list(P[cls]["female_orig"]["bbox"][:3]) + [BOTTOMS[cls]], pad=2)
    if kind == "skirt":
        bb = list(P[cls]["female_orig"]["bbox"]); bb[3] += 18; reg = region(parts[13], "any", bb, pad=2)
    from cut import CROP
    W, H = CROP[2] - CROP[0], CROP[3] - CROP[1]
    m = reg.crop(CROP).resize(im.size, Image.NEAREST)
    s2 = Image.new("RGBA", im.size); s2.paste(im); full = load_full_alpha(im)
    from PIL import ImageChops
    s2.putalpha(ImageChops.multiply(full, m))
    out = no_skin(s2)
    if kind == "top" and "plate" not in suit:  # steel has cool tones too; only leather tops sit over trousers
        no_cloth(out)
    return clean(out, 3000)


def load_full_alpha(im, white=225):
    cand = im.convert("L").point(lambda v: 255 if v >= white else 0); w, h = cand.size
    for seed in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
        if cand.getpixel(seed) == 255:
            ImageDraw.floodfill(cand, seed, 128)
    return cand.point(lambda v: 0 if v == 128 else 255)


GROUND = {"FemaleLeatherChest": ("leather_f_top_skirt", "top", "0x1C06 0x1C07"),
          "LeatherBustierArms": ("leather_f_bustier_shorts", "top", "0x1C0A 0x1C0B"),
          "LeatherShorts": ("leather_f_bustier_shorts", "shorts", "0x1C00 0x1C01"),
          "LeatherSkirt": ("leather_f_top_skirt", "skirt", "0x1C08 0x1C09"),
          "FemaleStuddedChest": ("studded_f_top", "top", "0x1C02 0x1C03"),
          "StuddedBustierArms": ("studded_f_bustier", "top", "0x1C0C 0x1C0D"),
          "FemalePlateChest": ("plate_f", "top", "0x1C04 0x1C05")}
SIZES = {s: tuple(v) for r in json.load(open(os.path.join(LOCAL, "pieces.json"))) for s, v in r["static_sizes"].items() if v}
for cls, (suit, kind, ids) in GROUND.items():
    a_id, b_id = ids.split()
    g = ground(big_piece(suit, cls, kind), SIZES[a_id], tilt=-20)
    g.save(f"{OUT}/static_{a_id}.png"); ImageOps.mirror(g).save(f"{OUT}/static_{b_id}.png")
ground(src["HeaterShield"], SIZES["0x1B76"], tilt=-30).save(f"{OUT}/static_0x1B76.png")
# Studded legs, other facing: the helper's finished 0x13E1 turned the other way.
ImageOps.mirror(Image.open(r"C:\Users\jmsbl\uo-shard\tools\worldart\static\0x13E1.png").convert("RGBA")).save(f"{OUT}/static_0x13DA.png")
print("done", len(os.listdir(OUT)))

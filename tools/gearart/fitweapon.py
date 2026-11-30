import os
HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = os.path.join(HERE, "local")
os.makedirs(LOCAL, exist_ok=True)
os.chdir(HERE)
"""Fit a generated upright weapon/shield picture into its paperdoll slot: same tilt, length and grip position as
the original's placement (measured), hard alpha, on the 260x237 canvas."""
import json, sys
from PIL import Image, ImageDraw
AX = json.load(open(os.path.join(LOCAL, "axes.json"))); P = {r["cls"]: r for r in json.load(open(os.path.join(LOCAL, "pieces.json")))}
P["Katana"] = {"male_orig": {"bbox": (41, 36, 51, 129)}}

def cutout(im, white=228, crop=None):
    im = im.convert("RGB")
    if crop: im = im.crop(crop)
    cand = im.convert("L").point(lambda v: 255 if v >= white else 0)
    w, h = cand.size
    for seed in [(0, 0), (w-1, 0), (0, h-1), (w-1, h-1), (w//2, 0), (w//2, h-1), (0, h//2), (w-1, h//2)]:
        if cand.getpixel(seed) == 255: ImageDraw.floodfill(cand, seed, 128)
    a = cand.point(lambda v: 0 if v == 128 else 255)
    out = im.convert("RGBA"); out.putalpha(a)
    return out.crop(a.getbbox())

def fit(item, cls, widen=1.25, tilt=True):
    ax = AX[cls]; bx0, by0, bx1, by1 = P[cls]["male_orig"]["bbox"]
    if tilt and abs(ax["deg"]) >= 2:
        item = item.rotate(ax["deg"], resample=Image.BICUBIC, expand=True)
        item = item.crop(item.getchannel("A").getbbox())
    H, W = by1 - by0 + 1, bx1 - bx0 + 1
    s = min(H / item.height, W * widen / item.width)
    tw, th = max(1, round(item.width * s)), max(1, round(item.height * s))
    small = item.resize((tw, th), Image.LANCZOS)
    a = small.getchannel("A").point(lambda v: 255 if v >= 110 else 0); small.putalpha(a)
    canvas = Image.new("RGBA", (260, 237), (0, 0, 0, 0))
    canvas.alpha_composite(small, (round((bx0 + bx1) / 2 - tw / 2), by1 + 1 - th))
    return canvas

"""A 2D finishing pass for the 3D-rendered models, so they sit closer to the shard's drawn art: a soft contrast curve
(no clipped highlights), a little more colour, sharpening, inner lines where a light area meets a darker one, a top
rim light and a shared-looking reduced palette; the dark outline kept exact.

Two strengths: "medium" for bosses and big monsters, "mild" for everything else. Each model folder gets a
.finished marker so it is never applied twice (a fresh render deletes the folder and the marker with it).
Robed bodies get their dyeable cloth set back to exact grey afterwards (steel.cloth_grey), or dyes would break.

    tools/.venv/Scripts/python.exe tools/animforge/finish2d.py [--only name,name] [--recolour-only]
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

HERE = Path(__file__).resolve().parent
MODELS = HERE / "models"

MILD = dict(k=2.0, sat=1.12, sharp=70, inner=0.65, rim=0.08, colours=56)
MEDIUM = dict(k=3.0, sat=1.25, sharp=110, inner=0.55, rim=0.14, colours=40)
LAYER = dict(MILD, rim=0.0)  # armour and weapon layers: no rim light (it would draw lines where pieces meet)

MEDIUM_MODELS = ["boss-winter-tyrant-3d", "boss-crypt-queen-3d", "boss-bone-king-3d", "boss-daemon-prince-3d",
                 "brute-3d", "pumpkinhulk-3d"]
MILD_MODELS = ["preclass-human", "preclass-human-female", "robe3d-preclass-male", "robe3d-preclass-female", "guard-3d",
               "vampire-3d", "paladin-3d", "erika-3d", "brigand-3d", "cursed-3d", "savage-3d", "savage-shaman-3d",
               "hired-fighter-3d", "protector-3d"]
LAYER_PREFIXES = ("armor3d-", "weapon3d-", "cloth3d-")
ROBED = {"robe3d-preclass-male", "robe3d-preclass-female"}


def finish(im, k, sat, sharp, inner, rim, colours):
    alpha = np.array(im.getchannel("A"))
    solid = alpha > 0
    orig = np.array(im.convert("RGB")).astype(np.int32)
    outline = solid & (orig[..., 0] < 40) & (orig[..., 1] < 30) & (orig[..., 2] < 30)

    rgb = ImageEnhance.Color(im.convert("RGB")).enhance(sat)
    rgb = rgb.filter(ImageFilter.UnsharpMask(radius=1.0, percent=sharp, threshold=3))
    v = np.arange(256) / 255.0
    lut = (255 * (0.5 + np.tanh((v - 0.5) * k) / (2 * np.tanh(0.5 * k)))).astype(np.uint8)
    a = lut[np.array(rgb)].astype(np.float32)

    lum = 0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]
    # inner lines: a pixel next to a much lighter, differently coloured neighbour goes darker
    line = np.zeros_like(solid)
    for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        n = np.roll(np.roll(a, dy, 0), dx, 1)
        nl = np.roll(np.roll(lum, dy, 0), dx, 1)
        ns = np.roll(np.roll(solid, dy, 0), dx, 1)
        line |= solid & ns & (nl - lum > 60) & (np.abs(a - n).sum(-1) > 120)
    a[line] *= inner
    if rim:
        top = solid & ~np.roll(solid, 1, 0)
        a[top] = np.minimum(255, a[top] * (1 + rim))

    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGB")
    out = out.quantize(colours, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    o = np.array(out)
    o[outline] = (26, 16, 18)
    res = np.dstack([o, alpha])
    res[~solid] = 0
    return Image.fromarray(res.astype(np.uint8), "RGBA")


def red_to_blue(im):
    """The savage shaman's red cloth to blue (strong reds only; skin, which is less saturated and more orange, stays)."""
    a = np.array(im).astype(np.float32)
    rgb = a[..., :3] / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    red = (a[..., 3] > 0) & (r >= mx - 1e-6) & (sat > 0.5) & (g < r * 0.55) & (b < r * 0.6) & (mx > 0.15)
    # a deep royal blue, shaded by the red's own brightness
    a[red, 0], a[red, 1], a[red, 2] = r[red] * 0.22 * 255, r[red] * 0.36 * 255, r[red] * 0.80 * 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def run(folder, params, recolour=None):
    mark = folder / ".finished"
    if mark.exists():
        return 0
    n = 0
    for p in folder.rglob("*.png"):
        im = Image.open(p).convert("RGBA")
        if recolour:
            im = recolour(im)
        im = finish(im, **params)
        if folder.name in ROBED or folder.name.startswith("cloth3d-"):  # dyeable: back to exact grey
            import steel
            im = steel.cloth_grey(im.copy())
        im.save(p)
        n += 1
    mark.write_text("2D finish applied\n")
    return n


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only")
    a = ap.parse_args()
    only = set(a.only.split(",")) if a.only else None
    jobs = [(m, MEDIUM) for m in MEDIUM_MODELS] + [(m, MILD) for m in MILD_MODELS]
    jobs += [(d.name, LAYER) for d in sorted(MODELS.iterdir())
             if d.is_dir() and d.name.startswith(LAYER_PREFIXES) and "preclass" in d.name]
    import sys
    sys.path.insert(0, str(HERE))
    for name, params in jobs:
        if only and name not in only:
            continue
        folder = MODELS / name
        if not folder.is_dir():
            print("missing:", name)
            continue
        n = run(folder, params, red_to_blue if name == "savage-shaman-3d" else None)
        print(f"{name}: {n} frames" if n else f"{name}: already finished")


if __name__ == "__main__":
    main()

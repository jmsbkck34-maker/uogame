"""Copies a model to a new body with one colour family swapped (e.g. the Dragon's red scales to the Drake's
bronze-green), keeping everything else - the gold belly, ivory horns, the outline - as drawn.

    tools/.venv/Scripts/python.exe tools/animforge/recolour_model.py dragon drake 1360 --name Drake \
        --from-hue 345 25 --to-hue 85 --sat 0.85
"""
import argparse
import colorsys
import json
import shutil
from pathlib import Path

from PIL import Image

MODELS = Path(__file__).resolve().parent / "models"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("body", type=int)
    ap.add_argument("--name")
    ap.add_argument("--from-hue", type=float, nargs=2, default=[345, 25], help="hue range in degrees (wraps)")
    ap.add_argument("--to-hue", type=float, required=True)
    ap.add_argument("--sat", type=float, default=1.0, help="saturation multiplier for swapped pixels")
    ap.add_argument("--min-sat", type=float, default=0.22)
    a = ap.parse_args()

    lo, hi = a.from_hue
    def in_range(deg):
        return lo <= deg <= hi if lo <= hi else deg >= lo or deg <= hi

    src, dst = MODELS / a.src, MODELS / a.dst
    if dst.exists():
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    meta = json.loads((dst / "model.json").read_text())
    meta.update(name=a.name or meta["name"], body=a.body, recolouredFrom=a.src)
    (dst / "model.json").write_text(json.dumps(meta, indent=2) + "\n")

    n = 0
    for f in dst.rglob("*.png"):
        im = Image.open(f).convert("RGBA")
        px = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, al = px[x, y]
                if al == 0:
                    continue
                h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                if s >= a.min_sat and in_range(h * 360):
                    nr, ng, nb = colorsys.hsv_to_rgb(a.to_hue / 360, min(1, s * a.sat), v)
                    px[x, y] = (int(nr * 255), int(ng * 255), int(nb * 255), al)
        im.save(f)
        n += 1
    print(f"{a.dst}: {n} frames recoloured, body {a.body}")


if __name__ == "__main__":
    main()

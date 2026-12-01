"""Makes a bigger (or smaller) copy of a drawn model as a new body: every frame scaled by the same factor on a
canvas scaled to match, with the anchor (feet) moved with it. Used for stand-ins such as the Greater Imp (the imp
at 200%, body 1840) until a creature gets its own art.

    tools/.venv/Scripts/python.exe tools/animforge/scale_model.py imp greater-imp 1840 2.0 --name "Greater Imp"

Then build as usual (README). Rerun after the source model changes; the copy is replaced.
"""
import argparse
import json
import shutil
from pathlib import Path

from PIL import Image, ImageFilter

MODELS = Path(__file__).resolve().parent / "models"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("body", type=int)
    ap.add_argument("factor", type=float)
    ap.add_argument("--name")
    a = ap.parse_args()

    src, dst = MODELS / a.src, MODELS / a.dst
    if dst.exists():
        shutil.rmtree(dst)
    dst.mkdir(parents=True)

    meta = json.loads((src / "model.json").read_text())
    ax, ay = meta["anchor"]
    meta.update(name=a.name or meta["name"], body=a.body, anchor=[round(ax * a.factor), round(ay * a.factor)])
    meta["scaledFrom"] = {"model": a.src, "factor": a.factor}
    (dst / "model.json").write_text(json.dumps(meta, indent=2) + "\n")

    count = 0
    for f in src.rglob("*.png"):
        out = dst / f.relative_to(src)
        out.parent.mkdir(parents=True, exist_ok=True)
        im = Image.open(f).convert("RGBA")
        size = (round(im.width * a.factor), round(im.height * a.factor))
        big = im.resize(size, Image.LANCZOS)
        if a.factor > 1:
            big = big.filter(ImageFilter.UnsharpMask(1.0, 60, 2))
        # Keep edges clean: no half-transparent fringe around the figure (UO frames are on/off).
        alpha = big.getchannel("A").point(lambda v: 255 if v >= 128 else 0)
        big.putalpha(alpha)
        big.save(out)
        count += 1

    print(f"{a.dst}: {count} frames at {a.factor:g}x, body {a.body}, anchor {meta['anchor']}")


if __name__ == "__main__":
    main()

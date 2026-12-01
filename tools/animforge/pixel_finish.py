"""Gives rendered frames (Blender, tools/animforge/blender) the look of the shard's drawn models: hard edges (no
half-transparent fringe), a one-pixel dark outline round the figure, and one shared palette for every frame of the
model so colours don't flicker between frames. Frames are trimmed to a common canvas around the anchor.

    tools/.venv/Scripts/python.exe tools/animforge/pixel_finish.py <rendered folder> <model folder> \
        --name Dragon --body 1381 --kind monster --anchor 128 176 [--colours 64]

<rendered folder> holds <action>/<direction>/NN.png (as uo_render.py writes them); the model folder is replaced.
"""
import argparse
import json
import shutil
from pathlib import Path

from PIL import Image, ImageFilter

OUTLINE = (26, 16, 18, 255)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("--name", required=True)
    ap.add_argument("--body", type=int, required=True)
    ap.add_argument("--kind", default="monster")
    ap.add_argument("--anchor", type=int, nargs=2, default=[128, 176])
    ap.add_argument("--colours", type=int, default=64)
    ap.add_argument("--pad", type=int, default=4)
    a = ap.parse_args()

    src, dst = Path(a.src), Path(a.dst)
    files = sorted(src.rglob("*.png"))
    frames = {f: Image.open(f).convert("RGBA") for f in files}

    # Hard edges first, so the outline hugs the real silhouette.
    for f, im in frames.items():
        alpha = im.getchannel("A").point(lambda v: 255 if v >= 110 else 0)
        im.putalpha(alpha)

    # One palette for the whole model, from a strip of every frame's opaque pixels.
    strip_w = 0
    parts = []
    for im in frames.values():
        rgb = Image.new("RGB", im.size, (0, 0, 0))
        rgb.paste(im, mask=im.getchannel("A"))
        bbox = im.getbbox()
        if bbox:
            parts.append(rgb.crop(bbox))
            strip_w += bbox[2] - bbox[0]
    strip_h = max(p.height for p in parts)
    strip = Image.new("RGB", (strip_w, strip_h), (0, 0, 0))
    x = 0
    for p in parts:
        strip.paste(p, (x, 0))
        x += p.width
    palette = strip.quantize(a.colours, method=Image.Quantize.MEDIANCUT)

    # Common canvas: the union of every frame's box, padded for the outline.
    boxes = [im.getbbox() for im in frames.values() if im.getbbox()]
    left = max(0, min(b[0] for b in boxes) - a.pad)
    top = max(0, min(b[1] for b in boxes) - a.pad)
    right = max(b[2] for b in boxes) + a.pad
    bottom = max(b[3] for b in boxes) + a.pad

    if dst.exists():
        shutil.rmtree(dst)
    for f, im in frames.items():
        alpha = im.getchannel("A")
        rgb = Image.new("RGB", im.size, (0, 0, 0))
        rgb.paste(im, mask=alpha)
        q = rgb.quantize(palette=palette, dither=Image.Dither.NONE).convert("RGB")
        out = Image.new("RGBA", im.size, (0, 0, 0, 0))
        # Outline: one pixel outside the silhouette (4-neighbour grow).
        grown = alpha.filter(ImageFilter.MaxFilter(3))
        ring = Image.eval(grown, lambda v: v)  # copy
        ring.paste(0, mask=alpha)
        out.paste(OUTLINE, mask=ring)
        out.paste(q, mask=alpha)
        out = out.crop((left, top, right, bottom))
        target = dst / f.relative_to(src)
        target.parent.mkdir(parents=True, exist_ok=True)
        out.save(target)

    anchor = [a.anchor[0] - left, a.anchor[1] - top]
    (dst / "model.json").write_text(json.dumps(
        {"name": a.name, "body": a.body, "kind": a.kind, "anchor": anchor,
         "note": "Rendered in Blender from a Scenario 3D model, finished by pixel_finish.py"}, indent=2) + "\n")
    print(f"{len(frames)} frames -> {dst} (canvas {right - left}x{bottom - top}, anchor {anchor}, {a.colours} colours)")


if __name__ == "__main__":
    main()

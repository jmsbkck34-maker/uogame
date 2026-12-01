"""Kasey, the crazy cat lady (Britain): a copy of the female archmage (models/archmage-player-female, body 1095)
with her robe and hat made white. Blue and violet cloth pixels become soft whites with their shading kept; skin,
hair, gold trim, the staff and its crystal and the dark outline stay as drawn.

    tools/.venv/Scripts/python.exe tools/animforge/recolour_kasey.py [--preview out.png]
"""
import colorsys
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

MODELS = Path(__file__).resolve().parent / "models"
SRC = MODELS / "archmage-player-female"
DST = MODELS / "kasey"
BODY = 1008
# An NPC needs only these; AnimForge borrows the rest for a people model.
ACTIONS = ["stand", "walk_unarmed", "run_unarmed", "fidget1", "fidget2", "gethit", "die1", "turn", "emote_bow"]


def whiten(im):
    im = im.convert("RGBA")
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            deg = h * 360
            # Cloth: blues and violets with some colour (not the cyan crystal, not the near-black outline).
            if 205 <= deg <= 310 and s >= 0.15 and v >= 0.10:
                nv = 0.34 + 0.66 * min(1.0, (v - 0.10) / 0.55)  # dark folds a soft grey, lit cloth near white
                nr, ng, nb = colorsys.hsv_to_rgb(0.11, 0.06, nv)  # a touch warm, like linen
                px[x, y] = (int(nr * 255), int(ng * 255), int(nb * 255), a)
    return im


def main():
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        frames = [Image.open(SRC / "stand" / d / "01.png") for d in ("down", "left", "up")]
        sheet = Image.new("RGBA", (144 * 6, 112), (40, 40, 46, 255))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f.convert("RGBA"), (i * 144, 0))
            sheet.alpha_composite(whiten(f), ((i + 3) * 144, 0))
        sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(out)
        return

    if DST.exists():
        shutil.rmtree(DST)
    DST.mkdir()
    n = 0
    for action in ACTIONS:
        for png in (SRC / action).rglob("*.png"):
            to = DST / png.relative_to(SRC)
            to.parent.mkdir(parents=True, exist_ok=True)
            whiten(Image.open(png)).save(to)
            n += 1
    model = json.loads((SRC / "model.json").read_text(encoding="utf-8"))
    model.update(name="Kasey", body=BODY)
    (DST / "model.json").write_text(json.dumps(model, indent=2) + "\n", encoding="utf-8")
    print(f"kasey: {n} frames")


if __name__ == "__main__":
    main()
